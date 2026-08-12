// @vitest-environment jsdom

import "@testing-library/jest-dom/vitest";
import { cleanup, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

type FetchHandler = (input: RequestInfo | URL, init?: RequestInit) => Promise<Response>;

const originalFetch = globalThis.fetch;

const createdOrder = {
  id: "11111111-1111-4111-8111-111111111111",
  number: "ORD-TEST-001",
  senderCity: "Санкт-Петербург",
  senderAddress: "Невский проспект, 1",
  recipientCity: "Москва",
  recipientAddress: "Тверская улица, 10",
  cargoWeightKg: 12.5,
  pickupDate: "2026-08-12",
  createdAtUtc: "2026-08-11T12:00:00Z",
};

afterEach(() => {
  cleanup();
  globalThis.fetch = originalFetch;
  vi.restoreAllMocks();
  vi.resetModules();
  window.history.pushState({}, "", "http://localhost/");
});

describe("TC-UI-001 | SC-01, §10 | order creation form", () => {
  it("shows inline validation errors for the required delivery fields", async () => {
    const user = userEvent.setup();

    await loadApplicationAt("/orders/new", async () =>
      problemResponse(500, "Unexpected API call during client validation"),
    );

    await screen.findByRole("heading", { name: /новый заказ/i });
    await user.click(screen.getByRole("button", { name: /создать заказ/i }));

    expect(screen.getByLabelText(/город отправителя/i)).toHaveAccessibleDescription(/обязател/i);
    expect(screen.getByLabelText(/адрес отправителя/i)).toHaveAccessibleDescription(/обязател/i);
    expect(screen.getByLabelText(/город получателя/i)).toHaveAccessibleDescription(/обязател/i);
    expect(screen.getByLabelText(/адрес получателя/i)).toHaveAccessibleDescription(/обязател/i);
    expect(screen.getByLabelText(/вес груза/i)).toHaveAccessibleDescription(/обязател|больше 0/i);
    expect(screen.getByLabelText(/дата забора/i)).toHaveAccessibleDescription(/обязател|сегодня или позже/i);
  });

  it("submits a valid order, shows a toast, and navigates to the read-only detail page", async () => {
    const user = userEvent.setup();
    const fetchMock = await loadApplicationAt("/orders/new", creationApi);

    await user.type(await screen.findByLabelText(/город отправителя/i), createdOrder.senderCity);
    await user.type(screen.getByLabelText(/адрес отправителя/i), createdOrder.senderAddress);
    await user.type(screen.getByLabelText(/город получателя/i), createdOrder.recipientCity);
    await user.type(screen.getByLabelText(/адрес получателя/i), createdOrder.recipientAddress);
    await user.type(screen.getByLabelText(/вес груза/i), String(createdOrder.cargoWeightKg));
    await user.type(screen.getByLabelText(/дата забора/i), createdOrder.pickupDate);

    await user.click(screen.getByRole("button", { name: /создать заказ/i }));

    await waitFor(() => expect(fetchMock).toHaveBeenCalledWith(expect.stringMatching(/\/api\/orders$/), expect.anything()));
    expect(await screen.findByText(/заказ ORD-TEST-001 создан/i)).toBeVisible();
    await waitFor(() => expect(window.location.pathname).toBe(`/orders/${createdOrder.id}`));
    expect(await screen.findByText(createdOrder.number)).toBeVisible();
  });
});

describe("TC-UI-002 | SC-02-SC-03, §10, §12 | list and detail states", () => {
  it("shows a non-empty loading state while the order list is being requested", async () => {
    await loadApplicationAt("/orders", () => new Promise<Response>(() => undefined));

    expect(await screen.findByRole("status", { name: /загрузка заказов/i })).toBeVisible();
    expect(screen.queryByText(/заказов пока нет/i)).not.toBeInTheDocument();
  });

  it("shows the empty state and creation action when there are no orders", async () => {
    await loadApplicationAt("/orders", async () =>
      jsonResponse({
        items: [],
        page: 1,
        pageSize: 25,
        totalCount: 0,
      }),
    );

    expect(await screen.findByText(/заказов пока нет/i)).toBeVisible();
    expect(screen.getByRole("link", { name: /создать первый заказ|новый заказ/i })).toHaveAttribute("href", "/orders/new");
  });

  it("shows an API error state for the order list and retries on user request", async () => {
    const user = userEvent.setup();
    const fetchMock = await loadApplicationAt("/orders", async () =>
      problemResponse(500, "Orders list is unavailable"),
    );

    expect(await screen.findByText(/не удалось загрузить.*список|список.*не удалось загрузить/i)).toBeVisible();
    await user.click(screen.getByRole("button", { name: /повторить/i }));

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2));
  });

  it("renders order details as read-only content without edit or delete controls", async () => {
    await loadApplicationAt(`/orders/${createdOrder.id}`, async (input) => {
      const url = requestUrl(input);
      return url.pathname === `/api/orders/${createdOrder.id}` ? jsonResponse(createdOrder) : problemResponse(404, "Not Found");
    });

    expect(await screen.findByRole("heading", { name: new RegExp(createdOrder.number) })).toBeVisible();
    expect(screen.getByText(createdOrder.senderCity)).toBeVisible();
    expect(screen.getByText(createdOrder.senderAddress)).toBeVisible();
    expect(screen.getByText(createdOrder.recipientCity)).toBeVisible();
    expect(screen.getByText(createdOrder.recipientAddress)).toBeVisible();
    expect(screen.queryByRole("textbox")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /редактировать|удалить/i })).not.toBeInTheDocument();
    expect(screen.getByRole("link", { name: /к списку заказов/i })).toHaveAttribute("href", "/orders");
  });

  it("shows a clear not-found state for an unknown order id", async () => {
    await loadApplicationAt("/orders/missing-order-id", async () => problemResponse(404, "Order not found"));

    expect(await screen.findByRole("heading", { name: /заказ не найден/i })).toBeVisible();
    expect(screen.getByRole("link", { name: /к списку/i })).toHaveAttribute("href", "/orders");
  });
});

async function loadApplicationAt(path: string, handler: FetchHandler) {
  vi.resetModules();
  document.body.innerHTML = '<div id="root"></div><div id="app"></div>';
  window.history.pushState({}, "", `http://localhost${path}`);

  const fetchMock = vi.fn<FetchHandler>(handler);
  globalThis.fetch = fetchMock as unknown as typeof fetch;

  await import("./main");

  return fetchMock;
}

async function creationApi(input: RequestInfo | URL, init?: RequestInit) {
  const url = requestUrl(input);
  const method = requestMethod(input, init);

  if (url.pathname === "/api/orders" && method === "POST") {
    await expectValidCreateBody(input, init);
    return jsonResponse(createdOrder, {
      status: 201,
      headers: {
        Location: `/api/orders/${createdOrder.id}`,
      },
    });
  }

  if (url.pathname === `/api/orders/${createdOrder.id}` && method === "GET") {
    return jsonResponse(createdOrder);
  }

  return problemResponse(404, "Not Found");
}

async function expectValidCreateBody(input: RequestInfo | URL, init?: RequestInit) {
  const body = await readJsonBody(input, init);

  expect(body).toMatchObject({
    senderCity: createdOrder.senderCity,
    senderAddress: createdOrder.senderAddress,
    recipientCity: createdOrder.recipientCity,
    recipientAddress: createdOrder.recipientAddress,
    cargoWeightKg: createdOrder.cargoWeightKg,
    pickupDate: createdOrder.pickupDate,
  });
}

async function readJsonBody(input: RequestInfo | URL, init?: RequestInit) {
  if (typeof init?.body === "string") {
    return JSON.parse(init.body) as unknown;
  }

  if (init?.body instanceof FormData) {
    return Object.fromEntries(init.body.entries());
  }

  if (isRequest(input)) {
    return input.clone().json() as Promise<unknown>;
  }

  throw new Error("Expected create order request to send a JSON body.");
}

function requestUrl(input: RequestInfo | URL) {
  if (typeof input === "string") {
    return new URL(input, "http://localhost");
  }

  if (input instanceof URL) {
    return input;
  }

  return new URL(input.url, "http://localhost");
}

function requestMethod(input: RequestInfo | URL, init?: RequestInit) {
  if (init?.method) {
    return init.method.toUpperCase();
  }

  return isRequest(input) ? input.method.toUpperCase() : "GET";
}

function isRequest(input: RequestInfo | URL): input is Request {
  return typeof Request !== "undefined" && input instanceof Request;
}

function jsonResponse(body: unknown, init: ResponseInit = {}) {
  const headers = new Headers(init.headers);
  headers.set("Content-Type", "application/json");

  return Promise.resolve(
    new Response(JSON.stringify(body), {
      ...init,
      headers,
    }),
  );
}

function problemResponse(status: number, title: string) {
  return jsonResponse(
    {
      type: "about:blank",
      title,
      status,
    },
    { status },
  );
}
