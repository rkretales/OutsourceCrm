import { render, screen } from '@testing-library/react'
import { App } from './App'

test('names the product', async () => {
  render(<App />)

  expect(await screen.findByRole('heading', { name: 'Outsource Company CRM' })).toBeInTheDocument()
})
