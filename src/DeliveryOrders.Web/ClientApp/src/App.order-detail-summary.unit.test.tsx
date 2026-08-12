import { cleanup, render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import { AppRoutes } from './App';

const order = {
  id: '22222222-2222-2222-2222-222222222222',
  number: 'ORD-20260811131012924-85D8ABA5',
  senderCity: 'Санкт-Петербург',
  senderAddress: 'Невский проспект, 1',
  recipientCity: 'Москва',
  recipientAddress: 'Тверская улица, 10',
  cargoWeightKg: 12.5,
  pickupDate: '2026-08-12',
  createdAtUtc: '2026-08-11T13:10:00Z',
};

describe('Order detail summary', () => {
  beforeEach(() => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(jsonResponse(order)));
  });

  afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
  });

  test('presents pickup date and cargo weight as separate readable metrics', async () => {
    render(
      <MemoryRouter initialEntries={[`/orders/${order.id}`]}>
        <AppRoutes />
      </MemoryRouter>,
    );

    const summary = await screen.findByRole('region', { name: /краткие параметры заказа/i });

    expect(within(summary).getByText('Дата забора')).toBeInTheDocument();
    expect(within(summary).getByText('12 августа 2026 г.')).toBeInTheDocument();
    expect(within(summary).getByText('Вес груза')).toBeInTheDocument();
    expect(within(summary).getByText('12,5 кг')).toBeInTheDocument();
  });
});

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}
