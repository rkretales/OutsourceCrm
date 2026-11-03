import type { ReactNode } from 'react'
import { Dialog as AriaDialog, Heading, Modal, ModalOverlay } from 'react-aria-components'
import { Button } from './Button'

interface DialogProps {
  title: string
  isOpen: boolean
  onOpenChange: (open: boolean) => void
  children: ReactNode
  /** `alertdialog` for confirmations that interrupt the user. */
  role?: 'dialog' | 'alertdialog'
}

export function Dialog({ title, isOpen, onOpenChange, children, role = 'dialog' }: DialogProps) {
  return (
    <ModalOverlay
      isOpen={isOpen}
      onOpenChange={onOpenChange}
      isDismissable={role === 'dialog'}
      className="fixed inset-0 z-20 flex items-start justify-center overflow-y-auto bg-black/40 px-4 py-16"
    >
      <Modal className="w-full max-w-lg rounded-lg border border-line bg-surface shadow-lg">
        <AriaDialog role={role} className="p-6 outline-none">
          <Heading slot="title" className="mb-4 text-lg font-semibold">
            {title}
          </Heading>
          {children}
        </AriaDialog>
      </Modal>
    </ModalOverlay>
  )
}

interface ConfirmDialogProps {
  title: string
  isOpen: boolean
  onOpenChange: (open: boolean) => void
  confirmLabel: string
  /** Danger by default; `primary` for a confirmation that is significant but not destructive. */
  confirmVariant?: 'danger' | 'primary'
  onConfirm: () => void
  isPending?: boolean
  children: ReactNode
}

/** Asks before an action that is hard to undo. */
export function ConfirmDialog({
  title,
  isOpen,
  onOpenChange,
  confirmLabel,
  confirmVariant = 'danger',
  onConfirm,
  isPending,
  children,
}: ConfirmDialogProps) {
  return (
    <Dialog title={title} isOpen={isOpen} onOpenChange={onOpenChange} role="alertdialog">
      <div className="text-sm text-ink">{children}</div>
      <div className="mt-6 flex justify-end gap-2">
        <Button onPress={() => onOpenChange(false)}>Cancel</Button>
        <Button variant={confirmVariant} onPress={onConfirm} isDisabled={isPending}>
          {confirmLabel}
        </Button>
      </div>
    </Dialog>
  )
}
