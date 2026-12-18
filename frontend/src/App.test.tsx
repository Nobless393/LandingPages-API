import { screen } from '@testing-library/react'
import { AppRoutes } from './App'
import { renderWithProviders } from './test/utils'

test('renders home', () => {
  renderWithProviders(<AppRoutes />, { route: '/' })
  expect(screen.getByRole('heading', { name: /LandingPages/ })).toBeInTheDocument()
})
