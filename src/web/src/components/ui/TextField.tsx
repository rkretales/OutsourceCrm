import {
  FieldError,
  Input,
  Label,
  Text,
  TextField as AriaTextField,
  type TextFieldProps as AriaTextFieldProps,
} from 'react-aria-components'

export interface TextFieldProps extends Omit<AriaTextFieldProps, 'children'> {
  label: string
  description?: string
  errorMessage?: string
  placeholder?: string
}

/** A labelled input. Server-side validation messages arrive through `errorMessage`. */
export function TextField({ label, description, errorMessage, placeholder, ...props }: TextFieldProps) {
  return (
    <AriaTextField {...props} isInvalid={props.isInvalid ?? Boolean(errorMessage)} className="flex flex-col gap-1.5">
      <Label className="text-sm font-medium text-ink">{label}</Label>
      <Input
        placeholder={placeholder}
        className={[
          'h-9 rounded-md border border-line-strong bg-surface px-3 text-sm text-ink',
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
