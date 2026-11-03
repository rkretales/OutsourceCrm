import { useController, type Control, type FieldPath, type FieldValues } from 'react-hook-form'
import { CheckboxGroup } from '@/components/ui/CheckboxGroup'
import { RadioGroup } from '@/components/ui/RadioGroup'
import { Select } from '@/components/ui/Select'
import { TextAreaField, type TextAreaFieldProps } from '@/components/ui/TextAreaField'
import { TextField, type TextFieldProps } from '@/components/ui/TextField'

/*
 * React Hook Form bindings for the React Aria fields. Zod owns validation, so the fields only show
 * its messages; forms set `validationBehavior="aria"` to keep the browser's own bubbles out of it.
 */

interface Bound<T extends FieldValues> {
  control: Control<T>
  name: FieldPath<T>
}

export function FormTextField<T extends FieldValues>({
  control,
  name,
  ...props
}: Bound<T> & Omit<TextFieldProps, 'name' | 'value' | 'onChange' | 'onBlur' | 'errorMessage'>) {
  const { field, fieldState } = useController({ control, name })
  return (
    <TextField
      {...props}
      name={field.name}
      value={field.value ?? ''}
      onChange={field.onChange}
      onBlur={field.onBlur}
      errorMessage={fieldState.error?.message}
    />
  )
}

export function FormCheckboxGroup<T extends FieldValues>({
  control,
  name,
  label,
  options,
}: Bound<T> & { label: string; options: { value: string; label: string; description?: string }[] }) {
  const { field } = useController({ control, name })
  return <CheckboxGroup label={label} value={field.value} onChange={field.onChange} options={options} />
}

export function FormSelect<T extends FieldValues>({
  control,
  name,
  ...props
}: Bound<T> & { label: string; options: { value: string; label: string }[]; isRequired?: boolean; placeholder?: string }) {
  const { field, fieldState } = useController({ control, name })
  return <Select {...props} value={field.value || null} onChange={field.onChange} errorMessage={fieldState.error?.message} />
}

export function FormRadioGroup<T extends FieldValues>({
  control,
  name,
  label,
  options,
}: Bound<T> & { label: string; options: { value: string; label: string; description?: string }[] }) {
  const { field } = useController({ control, name })
  return <RadioGroup label={label} value={field.value} onChange={field.onChange} options={options} />
}

export function FormTextAreaField<T extends FieldValues>({
  control,
  name,
  ...props
}: Bound<T> & Omit<TextAreaFieldProps, 'name' | 'value' | 'onChange' | 'onBlur' | 'errorMessage'>) {
  const { field, fieldState } = useController({ control, name })
  return (
    <TextAreaField
      {...props}
      name={field.name}
      value={field.value ?? ''}
      onChange={field.onChange}
      onBlur={field.onBlur}
      errorMessage={fieldState.error?.message}
    />
  )
}
