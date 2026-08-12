import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import { AppRoutes } from './App';

const tomorrow = '2026-08-12';

const order = {
  id: '11111111-1111-1111-1111-111111111111',
  number: 'ORD-20260811120000000-ABCD1234',
  senderCity: 'Санкт-Петербург',
  senderAddress: 'Невский проспект, 1',
  recipientCity: 'Москва',
  recipientAddress: 'Тверская улица, 10',
  cargoWeightKg: 12.5,
  pickupDate: tomorrow,
  createdAtUtc: '2026-08-11T09:00:00Z',
};

describe('Delivery Orders UI acceptance', () => {
  beforeEach(() => {
    vi.stubGlobal('fetch', vi.fn());
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  test('TC-UI-001: create form validates fields, submits order and navigates to read-only detail', async () => {
    const user = userEvent.setup();
    const fetchMock = vi.mocked(fetch);
    fetchMock.mockResolvedValueOnce(jsonResponse(order, 201));

    renderApp('/orders/new');

    await user.click(screen.getByRole('button', { name: /создать заказ/i }));

    expect(await screen.findByText(/укажите город отправителя/i)).toBeInTheDocument();
    expect(screen.getByText(/укажите адрес отправителя/i)).toBeInTheDocument();
    expect(screen.getByText(/укажите город получателя/i)).toBeInTheDocument();
    expect(screen.getByText(/укажите адрес получателя/i)).toBeInTheDocument();

    await user.type(screen.getByLabelText(/город отправителя/i), '  Санкт-Петербург  ');
    await user.type(screen.getByLabelText(/адрес отправителя/i), ' Невский проспект, 1 ');
    await user.type(screen.getByLabelText(/город получателя/i), ' Москва ');
    await user.type(screen.getByLabelText(/адрес получателя/i), ' Тверская улица, 10 ');
    await user.type(screen.getByLabelText(/вес груза/i), '12.5');
    await user.type(screen.getByLabelText(/дата забора/i), tomorrow);
    await user.click(screen.getByRole('button', { name: /создать заказ/i }));

    await waitFor(() => {
      expect(fetchMock).toHaveBeenLastCalledWith(
        '/api/orders',
        expect.objectContaining({
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            senderCity: 'Санкт-Петербург',
            senderAddress: 'Невский проспект, 1',
            recipientCity: 'Москва',
            recipientAddress: 'Тверская улица, 10',
            cargoWeightKg: 12.5,
            pickupDate: tomorrow,
          }),
        }),
      );
    });

    expect(await screen.findByText(`Заказ ${order.number} создан`)).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: order.number })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /редактировать|удалить/i })).not.toBeInTheDocument();
  });

  test('TC-UI-002: list, detail and 404 states are visible and read-only', async () => {
    const fetchMock = vi.mocked(fetch);
    fetchMock.mockImplementation(async (input) => {
      const url = String(input);
      if (url.startsWith('/api/orders?page=')) {
        return jsonResponse({ items: [order], page: 1, pageSize: 25, totalCount: 1 });
      }

      if (url === `/api/orders/${order.id}`) {
        return jsonResponse(order);
      }

      return jsonResponse({ title: 'Заказ не найден', status: 404 }, 404);
    });

    const user = userEvent.setup();
    renderApp('/orders');

    expect(screen.getByText(/загрузка заказов/i)).toBeInTheDocument();
    const rowLink = await screen.findByRole('link', { name: new RegExp(order.number) });
    expect(screen.getByText(/все принятые заказы/i)).toBeInTheDocument();
    expect(screen.queryByRole('searchbox')).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /фильтр|тёмная тема/i })).not.toBeInTheDocument();

    await user.click(rowLink);

    expect(await screen.findByRole('heading', { name: order.number })).toBeInTheDocument();
    expect(screen.getByText(order.senderAddress)).toBeInTheDocument();
    expect(screen.getByText(order.recipientAddress)).toBeInTheDocument();
    expect(screen.queryByRole('textbox')).not.toBeInTheDocument();

    renderApp(`/orders/${crypto.randomUUID()}`);

    expect(await screen.findByRole('heading', { name: /заказ не найден/i })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /к списку заказов/i })).toBeInTheDocument();
  });

  test('TC-UI-002: empty and API error states are actionable', async () => {
    const fetchMock = vi.mocked(fetch);
    fetchMock.mockResolvedValueOnce(jsonResponse({ items: [], page: 1, pageSize: 25, totalCount: 0 }));

    renderApp('/orders');

    expect(await screen.findByText(/заказов пока нет/i)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /создать первый заказ/i })).toHaveAttribute('href', '/orders/new');

    fetchMock.mockReset();
    fetchMock.mockResolvedValueOnce(jsonResponse({ title: 'Ошибка' }, 500));
    renderApp('/orders');

    const alert = await screen.findByRole('alert');
    expect(within(alert).getByText(/список не удалось загрузить/i)).toBeInTheDocument();
    expect(within(alert).getByRole('button', { name: /повторить/i })).toBeInTheDocument();
  });
});

function renderApp(route: string) {
  cleanup();
  return render(
    <MemoryRouter initialEntries={[route]}>
      <AppRoutes />
    </MemoryRouter>,
  );
}

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}
