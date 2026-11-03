import { CompanyDate } from '@/components/CompanyDate'
import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog } from '@/components/ui/Dialog'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { SearchField } from '@/components/ui/SearchField'
import { useCan } from '@/features/auth/permissions'
import { useDebouncedValue } from '@/lib/useDebouncedValue'
import { candidatesQuery, useAddCandidate, type Candidate } from './api'

const columns: Column<Candidate>[] = [
  {
    header: 'Name',
    cell: (c) => (
      <span>
        <span className="block font-medium">{c.fullName}</span>
        {c.headline && <span className="block text-xs text-muted">{c.headline}</span>}
      </span>
    ),
  },
  { header: 'Email', cell: (c) => <span className="text-muted">{c.email}</span> },
  { header: 'Phone', cell: (c) => c.phone ?? <span className="text-muted">—</span> },
  { header: 'Added', cell: (c) => <CompanyDate instant={c.createdAt} /> },
]

export function CandidatesPage() {
  const canManage = useCan('recruitment.manage')
  const [text, setText] = useState('')
  const search = useDebouncedValue(text)
  // The page belongs to one search: a new search starts again at page 1.
  const [paging, setPaging] = useState({ search, page: 1 })
  const page = paging.search === search ? paging.page : 1
  const setPage = (next: number) => setPaging({ search, page: next })
  const { data, isPending } = useQuery(candidatesQuery(page, search))
  const [adding, setAdding] = useState(false)

  return (
    <>
      <PageHeader
        title="Candidates"
        description="People the company is considering. A candidate can apply to several requests."
        actions={
          canManage && (
            <Button variant="primary" onPress={() => setAdding(true)}>
              New candidate
            </Button>
          )
        }
      />
      <div className="mb-3">
        <SearchField label="Search candidates" value={text} onChange={setText} />
      </div>
      <DataTable
        label="Candidates"
        columns={columns}
        rows={data?.items}
        rowKey={(c) => c.id}
        isLoading={isPending}
        empty={search ? 'No candidates match that search.' : 'No candidates yet.'}
      />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={setPage} />}
      {adding && <CandidateDialog onClose={() => setAdding(false)} />}
    </>
  )
}

const schema = z.object({
  fullName: z.string().trim().min(1, 'Enter the candidate’s name.').max(200),
  email: z.email('Enter an email address.'),
  phone: z.string().max(50),
  headline: z.string().max(200),
})

function CandidateDialog({ onClose }: { onClose: () => void }) {
  const add = useAddCandidate()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { fullName: '', email: '', phone: '', headline: '' },
  })

  const submit = handleSubmit(async ({ phone, headline, ...values }) => {
    setFailure(null)
    try {
      await add.mutateAsync({ ...values, phone: phone || null, headline: headline || null })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['fullName', 'email', 'phone', 'headline'], setError) || null)
    }
  })

  return (
    <Dialog title="New candidate" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="fullName" label="Full name" isRequired />
        <div className="grid grid-cols-2 gap-4">
          <FormTextField control={control} name="email" label="Email" type="email" isRequired />
          <FormTextField control={control} name="phone" label="Phone" type="tel" />
        </div>
        <FormTextField
          control={control}
          name="headline"
          label="Headline"
          description="A one-line summary, such as Support lead, 6 years."
        />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={add.isPending}>
            Add candidate
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
