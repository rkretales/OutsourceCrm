import {
  FieldError,
  Label,
  Text,
  TextArea,
  TextField as AriaTextField,
  type TextFieldProps as AriaTextFieldProps,
} from 'react-aria-components'

export interface TextAreaFieldProps extends Omit<AriaTextFieldProps, 'children'> {
  label: string
  description?: string
  errorMessage?: string
  rows?: number
}

/** A labelled multi-line input, for messages and notes. */
export function TextAreaField({ label, description, errorMessage, rows = 4, ...props }: TextAreaFieldProps) {
  return (
    <AriaTextField {...props} isInvalid={props.isInvalid ?? Boolean(errorMessage)} className="flex flex-col gap-1.5">
      <Label className="text-sm font-medium text-ink">{label}</Label>
      <TextArea
        rows={rows}
        className={[
          'rounded-md border border-line-strong bg-surface px-3 py-2 text-sm text-ink',
          'placeholder:text-muted data-[invalid]:border-danger',
          'data-[focused]:border-accent data-[focused]:outline-2 data-[focused]:outline-offset-0 data-[focused]:outline-accent/30',
        ].join(' ')}
      />
      {description && (
        <Text slot="description" className="text-xs text-muted">
          {description}
        </Text>
      )}
      <FieldError className="text-xs text-danger">{errorMessage}</FieldError>
    </AriaTextField>
  )
}
