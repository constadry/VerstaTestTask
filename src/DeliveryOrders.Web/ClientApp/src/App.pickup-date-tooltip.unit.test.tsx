import { cleanup, render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import { AppRoutes } from './App';

describe('Create order pickup date hint', () => {
  beforeEach(() => {
    vi.stubGlobal('fetch', vi.fn());
  });

  afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
  });

  test('shows the pickup date requirement as an accessible tooltip instead of permanent helper text', () => {
    render(
      <MemoryRouter initialEntries={['/orders/new']}>
        <AppRoutes />
      </MemoryRouter>,
    );

    const pickupDate = screen.getByLabelText(/дата забора/i);
    const field = pickupDate.closest('.field');

    expect(field).not.toBeNull();
    expect(within(field as HTMLElement).queryByText('Сегодня или позже', { selector: '.field-hint' })).not.toBeInTheDocument();

    const helpButton = within(field as HTMLElement).getByRole('button', { name: /подсказка: сегодня или позже/i });
    expect(helpButton).toHaveAttribute('aria-describedby', 'pickupDate-hint');
    expect(within(field as HTMLElement).getByRole('tooltip')).toHaveTextContent('Сегодня или позже');
  });
});
