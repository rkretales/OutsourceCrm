import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useController, useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormSelect, FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { CheckboxField } from '@/components/ui/CheckboxField'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { ConfirmDialog, Dialog } from '@/components/ui/Dialog'
import { useCan } from '@/features/auth/permissions'
import { useMe } from '@/features/auth/session'
import { formatDate, formatMoney, isoDatePattern } from '@/lib/format'
import {
  costPattern,
  deploymentStatusTone,
  deploymentsQuery,
  endReasonLabel,
  staffMemberQuery,
  useCancelDeployment,
  useChangeStaffMember,
  useEndDeployment,
  type Deployment,
  type EndReason,
  type StaffMember,
} from './api'

export function StaffMemberPage({ staffId }: { staffId: string }) {
  const { data: staff } = useSuspenseQuery(staffMemberQuery(staffId))
  const { data: deployments, isPending } = useQuery(deploymentsQuery({ staffMemberId: staffId }))
  const { company } = useMe()
  const canManage = useCan('staff.manage')
  const seesCost = useCan('rates.view')
  const cancel = useCancelDeployment()
  const [editing, setEditing] = useState(false)
  const [ending, setEnding] = useState<Deployment | null>(null)
  const [cancelling, setCancelling] = useState<Deployment | null>(null)

  const columns: Column<Deployment>[] = [
    { header: 'Client', cell: (d) => d.clientName },
    { header: 'Role', cell: (d) => d.roleTitle },
    { header: 'From', cell: (d) => formatDate(d.startDate) },
    { header: 'To', cell: (d) => (d.endDate ? formatDate(d.endDate) : <span className="text-muted">Open</span>) },
    {
      header: 'Status',
      cell: (d) => (
        <span className="flex flex-wrap items-center gap-1.5">
          <Badge tone={deploymentStatusTone[d.status]}>{d.status}</Badge>
          {d.endReason && <span className="text-xs text-muted">{endReasonLabel[d.endReason]}</span>}
        </span>
      ),
    },
    ...(canManage
      ? [
          {
            header: 'Actions',
            srOnlyHeader: true,
            align: 'right' as const,
            cell: (d: Deployment) =>
              d.status === 'Active' && !d.endDate ? (
                <Button size="sm" aria-label={`End deployment at ${d.clientName}`} onPress={() => setEnding(d)}>
                  End
                </Button>
              ) : d.status === 'Pending' ? (
                <Button size="sm" aria-label={`Cancel deployment at ${d.clientName}`} onPress={() => setCancelling(d)}>
                  Cancel
                </Button>
              ) : null,
          },
        ]
      : []),
  ]

  return (
    <>
      <nav aria-label="Breadcrumb" className="mb-2 text-sm text-muted">
        <Link to="/staff" className="hover:text-ink hover:underline">
          Staff
        </Link>
      </nav>
      <div className="mb-6 flex flex-wrap items-center gap-3">
        <h1 className="text-xl font-semibold">{staff.fullName}</h1>
        {staff.placement ? (
          <Badge tone={deploymentStatusTone[staff.placement.status]}>
            {staff.placement.status === 'Pending' ? 'Starting soon' : 'Placed'}
          </Badge>
        ) : (
          <Badge tone="warn">On the bench</Badge>
        )}
        {canManage && (
          <span className="ml-auto">
            <Button onPress={() => setEditing(true)}>Edit</Button>
          </span>
        )}
      </div>

      <section aria-labelledby="details-heading" className="mb-6 rounded-lg border border-line bg-surface p-5">
        <h2 id="details-heading" className="mb-3 text-sm font-semibold">
          Details
        </h2>
        <dl className="grid grid-cols-[10rem_1fr] gap-y-2 text-sm">
          <dt className="text-muted">Email</dt>
          <dd>{staff.email}</dd>
          <dt className="text-muted">Phone</dt>
          <dd>{staff.phone ?? '—'}</dd>
          <dt className="text-muted">Hired</dt>
          <dd>{formatDate(staff.hiredOn)}</dd>
          {seesCost && (
            <>
              <dt className="text-muted">Monthly cost</dt>
              <dd>{staff.monthlyCost == null ? '—' : formatMoney(staff.monthlyCost, company.currency)}</dd>
            </>
          )}
        </dl>
      </section>

      <section aria-labelledby="deployments-heading">
        <h2 id="deployments-heading" className="mb-3 text-sm font-semibold">
          Deployments
        </h2>
        {cancel.error && <Alert>{cancel.error.message}</Alert>}
        <DataTable
          label="Deployments"
          columns={columns}
          rows={deployments?.items}
          rowKey={(d) => d.id}
          isLoading={isPending}
          empty="Never placed yet."
        />
      </section>

      {editing && <EditStaffDialog staff={staff} onClose={() => setEditing(false)} />}
      {ending && <EndDeploymentDialog deployment={ending} onClose={() => setEnding(null)} />}
      <ConfirmDialog
        title="Cancel deployment"
        isOpen={cancelling !== null}
        onOpenChange={(open) => !open && setCancelling(null)}
        confirmLabel="Cancel deployment"
        isPending={cancel.isPending}
        onConfirm={() => cancelling && cancel.mutate(cancelling.id, { onSettled: () => setCancelling(null) })}
      >
        {staff.fullName} will not start at {cancelling?.clientName}. If they were hired for a request, it counts as a no-show and the
        position opens again.
      </ConfirmDialog>
    </>
  )
}

const reasons = Object.entries(endReasonLabel).map(([value, label]) => ({ value, label }))

const endSchema = z.object({
  endDate: z.string().regex(isoDatePattern, 'Enter the last day they work for the client.'),
  reason: z.string().min(1, 'Choose why the deployment ends.'),
  requestReplacement: z.boolean(),
})

function EndDeploymentDialog({ deployment, onClose }: { deployment: Deployment; onClose: () => void }) {
  const end = useEndDeployment()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(endSchema),
    defaultValues: { endDate: '', reason: '', requestReplacement: false },
  })
  const { field: replacement } = useController({ control, name: 'requestReplacement' })

  const submit = handleSubmit(async ({ reason, ...values }) => {
    setFailure(null)
    try {
      await end.mutateAsync({ id: deployment.id, ...values, reason: reason as EndReason })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['endDate', 'reason'], setError) || null)
    }
  })

  return (
    <Dialog title="End deployment" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        <p className="text-sm text-muted">
          {deployment.staffName} works for {deployment.clientName} until the end of the last day, then joins the bench.
        </p>
        {failure && <Alert>{failure}</Alert>}
        <div className="grid grid-cols-2 gap-4">
          <FormTextField control={control} name="endDate" label="Last day" type="date" isRequired />
          <FormSelect control={control} name="reason" label="Reason" isRequired options={reasons} />
        </div>
        <CheckboxField
          label={`Ask recruitment for a replacement ${deployment.roleTitle}`}
          isSelected={replacement.value}
          onChange={replacement.onChange}
        />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={end.isPending}>
            End deployment
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}

const editSchema = z.object({
  fullName: z.string().trim().min(1, 'Enter the person’s name.').max(200),
  email: z.email('Enter an email address.'),
  phone: z.string().max(50),
  monthlyCost: z.union([z.literal(''), z.string().regex(costPattern, 'Enter an amount, such as 950 or 950.50.')]),
})

function EditStaffDialog({ staff, onClose }: { staff: StaffMember; onClose: () => void }) {
  const seesCost = useCan('rates.view')
  const { company } = useMe()
  const change = useChangeStaffMember(staff.id)
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(editSchema),
    defaultValues: {
      fullName: staff.fullName,
      email: staff.email,
      phone: staff.phone ?? '',
      monthlyCost: staff.monthlyCost?.toString() ?? '',
    },
  })

  const submit = handleSubmit(async ({ monthlyCost, ...values }) => {
    setFailure(null)
    try {
      // Cost is sent only by people who can see it; emptying the field clears it.
      await change.mutateAsync({
        ...values,
        monthlyCost: seesCost && monthlyCost ? Number(monthlyCost) : null,
        clearMonthlyCost: seesCost && !monthlyCost && staff.monthlyCost != null,
      })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['fullName', 'email', 'phone', 'monthlyCost'], setError) || null)
    }
  })

  return (
    <Dialog title={`Edit ${staff.fullName}`} isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="fullName" label="Full name" isRequired />
        <div className="grid grid-cols-2 gap-4">
          <FormTextField control={control} name="email" label="Email" type="email" isRequired />
          <FormTextField control={control} name="phone" label="Phone" type="tel" />
        </div>
        {seesCost && (
          <FormTextField
            control={control}
            name="monthlyCost"
            label="Monthly cost"
            description={`In ${company.currency}`}
            inputMode="decimal"
          />
        )}
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={change.isPending}>
            Save
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
