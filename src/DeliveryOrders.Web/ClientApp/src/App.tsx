import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link, Navigate, Route, Routes, useLocation, useNavigate, useParams } from 'react-router-dom';

type OrderDto = {
  id: string;
  number: string;
  senderCity: string;
  senderAddress: string;
  recipientCity: string;
  recipientAddress: string;
  cargoWeightKg: number;
  pickupDate: string;
  createdAtUtc: string;
};

type OrdersPage = {
  items: OrderDto[];
  page: number;
  pageSize: number;
  totalCount: number;
};

type CreateOrderForm = {
  senderCity: string;
  senderAddress: string;
  recipientCity: string;
  recipientAddress: string;
  cargoWeightKg: string;
  pickupDate: string;
};

type FieldErrors = Partial<Record<keyof CreateOrderForm, string>>;

const emptyForm: CreateOrderForm = {
  senderCity: '',
  senderAddress: '',
  recipientCity: '',
  recipientAddress: '',
  cargoWeightKg: '',
  pickupDate: '',
};

const fieldLabels: Record<keyof CreateOrderForm, string> = {
  senderCity: 'Город отправителя',
  senderAddress: 'Адрес отправителя',
  recipientCity: 'Город получателя',
  recipientAddress: 'Адрес получателя',
  cargoWeightKg: 'Вес груза, кг',
  pickupDate: 'Дата забора',
};

const orderFieldRules = {
  cityMinLength: 2,
  cityMaxLength: 100,
  addressMinLength: 5,
  addressMaxLength: 250,
  maxCargoWeightKg: 99_999.999,
  cargoWeightFractionDigits: 3,
};

const ordersListDefaults = {
  page: 1,
  pageSize: 25,
};

export function AppRoutes() {
  return (
    <div className="app-shell">
      <header className="topbar">
        <Link className="brand" to="/orders" aria-label="Delivery Orders">
          <span className="brand-mark" aria-hidden="true">
            DO
          </span>
          <span>Delivery Orders</span>
        </Link>
        <Link className="button button-primary" to="/orders/new" aria-label="Открыть форму создания заказа">
          <span aria-hidden="true">+</span>
          Новый заказ
        </Link>
      </header>

      <Routes>
        <Route path="/" element={<Navigate to="/orders" replace />} />
        <Route path="/orders" element={<OrdersListPage />} />
        <Route path="/orders/new" element={<CreateOrderPage />} />
        <Route path="/orders/:id" element={<OrderDetailPage />} />
        <Route path="*" element={<NotFoundState />} />
      </Routes>
    </div>
  );
}

function OrdersListPage() {
  const [page, setPage] = useState<OrdersPage | null>(null);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');

  async function loadOrders() {
    setStatus('loading');
    try {
      const response = await fetch(`/api/orders?page=${ordersListDefaults.page}&pageSize=${ordersListDefaults.pageSize}`);
      if (!response.ok) {
        throw new Error('Failed to load orders.');
      }

      setPage(await response.json());
      setStatus('ready');
    } catch {
      setStatus('error');
    }
  }

  useEffect(() => {
    void loadOrders();
  }, []);

  return (
    <main className="page">
      <section className="page-heading">
        <div>
          <p className="eyebrow">Рабочий список</p>
          <h1>Заказы</h1>
          <p className="muted">Все принятые заказы</p>
        </div>
      </section>

      {status === 'loading' && <LoadingState />}
      {status === 'error' && (
        <div className="notice notice-error" role="alert">
          <div>
            <h2>Список не удалось загрузить</h2>
            <p>Проверьте подключение и попробуйте ещё раз.</p>
          </div>
          <button className="button button-secondary" type="button" onClick={() => void loadOrders()}>
            Повторить
          </button>
        </div>
      )}
      {status === 'ready' && page?.items.length === 0 && <EmptyOrdersState />}
      {status === 'ready' && page && page.items.length > 0 && <OrdersTable page={page} />}
    </main>
  );
}

function OrdersTable({ page }: { page: OrdersPage }) {
  return (
    <section className="surface">
      <div className="surface-header">
        <p>
          Найдено: <strong>{page.totalCount}</strong>
        </p>
      </div>
      <div className="orders-table" role="table" aria-label="Список заказов">
        <div className="orders-row orders-row-head" role="row">
          <span role="columnheader">Номер</span>
          <span role="columnheader">Откуда</span>
          <span role="columnheader">Куда</span>
          <span role="columnheader">Груз</span>
          <span role="columnheader">Забор</span>
          <span role="columnheader" aria-label="Открыть" />
        </div>
        {page.items.map((order) => (
          <Link
            className="orders-row orders-row-link"
            to={`/orders/${order.id}`}
            aria-label={`Открыть заказ ${order.number}`}
            key={order.id}
          >
            <span className="order-number">
              {order.number}
            </span>
            <span>
              <strong>{order.senderCity}</strong>
              <small>{order.senderAddress}</small>
            </span>
            <span>
              <strong>{order.recipientCity}</strong>
              <small>{order.recipientAddress}</small>
            </span>
            <span>{formatWeight(order.cargoWeightKg)}</span>
            <span>{formatDate(order.pickupDate)}</span>
            <span className="row-arrow" aria-hidden="true">
              →
            </span>
          </Link>
        ))}
      </div>
    </section>
  );
}

function CreateOrderPage() {
  const [form, setForm] = useState<CreateOrderForm>(emptyForm);
  const [errors, setErrors] = useState<FieldErrors>({});
  const [submitError, setSubmitError] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);
  const navigate = useNavigate();

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const nextErrors = validateForm(form);
    setErrors(nextErrors);
    setSubmitError('');

    if (Object.keys(nextErrors).length > 0) {
      return;
    }

    const cargoWeightKg = parseCargoWeightInput(form.cargoWeightKg);
    if (cargoWeightKg === null) {
      setErrors({ cargoWeightKg: 'Укажите вес груза больше 0 кг. Это обязательное поле.' });
      return;
    }

    const payload = {
      senderCity: form.senderCity.trim(),
      senderAddress: form.senderAddress.trim(),
      recipientCity: form.recipientCity.trim(),
      recipientAddress: form.recipientAddress.trim(),
      cargoWeightKg,
      pickupDate: form.pickupDate,
    };

    setIsSubmitting(true);
    try {
      const response = await fetch('/api/orders', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      });

      if (!response.ok) {
        await applyProblemDetails(response, setErrors, setSubmitError);
        return;
      }

      const order: OrderDto = await response.json();
      navigate(`/orders/${order.id}`, {
        state: {
          order,
          toast: `Заказ ${order.number} создан`,
        },
      });
    } catch {
      setSubmitError('Заказ не удалось создать. Попробуйте ещё раз.');
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <main className="page">
      <Link className="back-link" to="/orders">
        ← К списку заказов
      </Link>
      <section className="page-heading">
        <div>
          <p className="eyebrow">Новая приёмка</p>
          <h1>Новый заказ</h1>
          <p className="muted">Заполните данные для приёмки груза</p>
        </div>
      </section>

      <form className="order-form" onSubmit={handleSubmit} noValidate>
        <section className="form-section">
          <h2>Откуда</h2>
          <Field
            name="senderCity"
            label={fieldLabels.senderCity}
            value={form.senderCity}
            error={errors.senderCity}
            placeholder="Санкт-Петербург"
            onChange={(value) => setForm({ ...form, senderCity: value })}
          />
          <Field
            name="senderAddress"
            label={fieldLabels.senderAddress}
            value={form.senderAddress}
            error={errors.senderAddress}
            placeholder="Невский проспект, 1"
            onChange={(value) => setForm({ ...form, senderAddress: value })}
          />
        </section>

        <section className="form-section">
          <h2>Куда</h2>
          <Field
            name="recipientCity"
            label={fieldLabels.recipientCity}
            value={form.recipientCity}
            error={errors.recipientCity}
            placeholder="Москва"
            onChange={(value) => setForm({ ...form, recipientCity: value })}
          />
          <Field
            name="recipientAddress"
            label={fieldLabels.recipientAddress}
            value={form.recipientAddress}
            error={errors.recipientAddress}
            placeholder="Тверская улица, 10"
            onChange={(value) => setForm({ ...form, recipientAddress: value })}
          />
        </section>

        <section className="form-section form-section-wide">
          <h2>Параметры груза</h2>
          <div className="params-grid">
            <Field
              name="cargoWeightKg"
              label={fieldLabels.cargoWeightKg}
              value={form.cargoWeightKg}
              error={errors.cargoWeightKg}
              inputMode="decimal"
              placeholder="12.5"
              onChange={(value) => setForm({ ...form, cargoWeightKg: value })}
            />
            <Field
              name="pickupDate"
              label={fieldLabels.pickupDate}
              value={form.pickupDate}
              error={errors.pickupDate}
              type="date"
              hint="Сегодня или позже"
              hintMode="tooltip"
              onChange={(value) => setForm({ ...form, pickupDate: value })}
            />
          </div>
        </section>

        {submitError && (
          <p className="form-error" role="alert">
            {submitError}
          </p>
        )}

        <div className="form-actions">
          <Link className="button button-secondary" to="/orders">
            Отменить
          </Link>
          <button className="button button-primary" type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Создаём…' : 'Создать заказ'}
          </button>
        </div>
      </form>
    </main>
  );
}

function OrderDetailPage() {
  const { id } = useParams();
  const location = useLocation();
  const initialState = location.state as { order?: OrderDto; toast?: string } | null;
  const [order, setOrder] = useState<OrderDto | null>(initialState?.order ?? null);
  const [toast] = useState(initialState?.toast ?? '');
  const [status, setStatus] = useState<'loading' | 'ready' | 'missing' | 'error'>(
    initialState?.order ? 'ready' : 'loading',
  );

  useEffect(() => {
    if (initialState?.order || !id) {
      return;
    }

    let isActive = true;

    async function loadOrder() {
      try {
        const response = await fetch(`/api/orders/${id}`);
        if (response.status === 404) {
          if (isActive) {
            setStatus('missing');
          }
          return;
        }

        if (!response.ok) {
          throw new Error('Failed to load order.');
        }

        const loadedOrder: OrderDto = await response.json();
        if (isActive) {
          setOrder(loadedOrder);
          setStatus('ready');
        }
      } catch {
        if (isActive) {
          setStatus('error');
        }
      }
    }

    void loadOrder();

    return () => {
      isActive = false;
    };
  }, [id, initialState?.order]);

  if (status === 'missing') {
    return <NotFoundState />;
  }

  if (status === 'loading') {
    return (
      <main className="page">
      <p className="loading-text" role="status" aria-label="Загрузка заказа">
        Загрузка заказа…
      </p>
      </main>
    );
  }

  if (status === 'error' || !order) {
    return (
      <main className="page">
        <div className="notice notice-error" role="alert">
          <h1>Заказ не удалось загрузить</h1>
          <Link className="button button-secondary" to="/orders">
            К списку заказов
          </Link>
        </div>
      </main>
    );
  }

  return (
    <main className="page">
      <Link className="back-link" to="/orders">
        ← К списку заказов
      </Link>
      {toast && <p className="toast">{toast}</p>}

      <section className="detail-heading">
        <div>
          <p className="eyebrow">Карточка заказа</p>
          <h1>{order.number}</h1>
          <p className="muted">Создан {formatDateTime(order.createdAtUtc)}</p>
        </div>
        <section className="summary-panel" aria-label="Краткие параметры заказа">
          <dl className="summary-metrics">
            <div className="summary-metric">
              <dt>Дата забора</dt>
              <dd>{formatDate(order.pickupDate)}</dd>
            </div>
            <div className="summary-metric">
              <dt>Вес груза</dt>
              <dd>{formatWeight(order.cargoWeightKg)}</dd>
            </div>
          </dl>
        </section>
      </section>

      <section className="detail-grid">
        <AddressBlock title="Откуда" city={order.senderCity} address={order.senderAddress} />
        <AddressBlock title="Куда" city={order.recipientCity} address={order.recipientAddress} />
      </section>
    </main>
  );
}

function Field({
  name,
  label,
  value,
  error,
  onChange,
  type = 'text',
  placeholder,
  inputMode,
  hint,
  hintMode = 'inline',
}: {
  name: keyof CreateOrderForm;
  label: string;
  value: string;
  error?: string;
  onChange: (value: string) => void;
  type?: string;
  placeholder?: string;
  inputMode?: 'decimal';
  hint?: string;
  hintMode?: 'inline' | 'tooltip';
}) {
  const errorId = `${name}-error`;
  const hintId = `${name}-hint`;
  const showTooltipHint = Boolean(hint && hintMode === 'tooltip');
  const describedBy = [
    error ? errorId : '',
    hint && !showTooltipHint ? hintId : '',
  ]
    .filter(Boolean)
    .join(' ');

  return (
    <div className="field">
      <div className="field-label-row">
        <label htmlFor={name}>{label}</label>
        {showTooltipHint && (
          <span className="field-help">
            <button
              aria-describedby={hintId}
              aria-label={`Подсказка: ${hint}`}
              className="field-help-trigger"
              type="button"
            >
              ?
            </button>
            <span className="field-tooltip" id={hintId} role="tooltip">
              {hint}
            </span>
          </span>
        )}
      </div>
      <input
        aria-describedby={describedBy || undefined}
        aria-invalid={Boolean(error)}
        id={name}
        inputMode={inputMode}
        name={name}
        onChange={(event) => onChange(event.target.value)}
        placeholder={placeholder}
        type={type}
        value={value}
      />
      {hint && !showTooltipHint && (
        <small className="field-hint" id={hintId}>
          {hint}
        </small>
      )}
      {error && (
        <span className="field-error" id={errorId}>
          {error}
        </span>
      )}
    </div>
  );
}

function LoadingState() {
  return (
    <section className="surface" aria-busy="true">
      <p className="loading-text" role="status" aria-label="Загрузка заказов">
        Загрузка заказов…
      </p>
      <div className="skeleton" />
      <div className="skeleton" />
      <div className="skeleton" />
    </section>
  );
}

function EmptyOrdersState() {
  return (
    <section className="empty-state">
      <h2>Заказов пока нет</h2>
      <p>Создайте первый заказ, чтобы он появился в рабочем списке.</p>
      <Link className="button button-primary" to="/orders/new">
        Создать первый заказ
      </Link>
    </section>
  );
}

function NotFoundState() {
  return (
    <main className="page">
      <section className="empty-state">
        <h1>Заказ не найден</h1>
        <p>Возможно, ссылка устарела или заказ был создан в другом окружении.</p>
        <Link className="button button-secondary" to="/orders">
          К списку заказов
        </Link>
      </section>
    </main>
  );
}

function AddressBlock({ title, city, address }: { title: string; city: string; address: string }) {
  return (
    <section className="detail-card">
      <h2>{title}</h2>
      <dl>
        <div>
          <dt>Город</dt>
          <dd>{city}</dd>
        </div>
        <div>
          <dt>Адрес</dt>
          <dd>{address}</dd>
        </div>
      </dl>
    </section>
  );
}

export function validateForm(form: CreateOrderForm, todayInMoscow = getTodayInMoscowIsoDate()) {
  const errors: FieldErrors = {};
  validateText(
    form.senderCity,
    'senderCity',
    orderFieldRules.cityMinLength,
    orderFieldRules.cityMaxLength,
    'Укажите город отправителя. Это обязательное поле.',
    errors,
  );
  validateText(
    form.senderAddress,
    'senderAddress',
    orderFieldRules.addressMinLength,
    orderFieldRules.addressMaxLength,
    'Укажите адрес отправителя. Это обязательное поле.',
    errors,
  );
  validateText(
    form.recipientCity,
    'recipientCity',
    orderFieldRules.cityMinLength,
    orderFieldRules.cityMaxLength,
    'Укажите город получателя. Это обязательное поле.',
    errors,
  );
  validateText(
    form.recipientAddress,
    'recipientAddress',
    orderFieldRules.addressMinLength,
    orderFieldRules.addressMaxLength,
    'Укажите адрес получателя. Это обязательное поле.',
    errors,
  );

  const weight = parseCargoWeightInput(form.cargoWeightKg);
  if (!form.cargoWeightKg.trim()) {
    errors.cargoWeightKg = 'Укажите вес груза больше 0 кг. Это обязательное поле.';
  } else if (weight === null) {
    errors.cargoWeightKg = 'Введите вес числом, например 12,5 кг.';
  } else if (weight <= 0) {
    errors.cargoWeightKg = 'Вес груза должен быть больше 0 кг.';
  } else if (weight > orderFieldRules.maxCargoWeightKg) {
    errors.cargoWeightKg = 'Вес груза не должен превышать 99 999,999 кг.';
  } else if (getFractionDigits(form.cargoWeightKg) > orderFieldRules.cargoWeightFractionDigits) {
    errors.cargoWeightKg = 'Вес груза должен иметь не больше 3 знаков после запятой.';
  }

  if (!form.pickupDate) {
    errors.pickupDate = 'Укажите дату забора. Это обязательное поле.';
  } else if (form.pickupDate < todayInMoscow) {
    errors.pickupDate = 'Дата забора не может быть в прошлом.';
  }

  return errors;
}

function validateText(
  value: string,
  field: keyof CreateOrderForm,
  minLength: number,
  maxLength: number,
  message: string,
  errors: FieldErrors,
) {
  const trimmed = value.trim();
  if (!trimmed) {
    errors[field] = message;
    return;
  }

  if (trimmed.length < minLength || trimmed.length > maxLength) {
    errors[field] = `Поле должно содержать от ${minLength} до ${maxLength} символов.`;
  }
}

export function parseCargoWeightInput(value: string) {
  const trimmed = value.trim();
  if (!trimmed) {
    return null;
  }

  if (!/^\d+(?:[,.]\d+)?$/.test(trimmed)) {
    return null;
  }

  const parsed = Number(trimmed.replace(',', '.'));
  return Number.isFinite(parsed) ? parsed : null;
}

function getFractionDigits(value: string) {
  const separatorIndex = Math.max(value.indexOf(','), value.indexOf('.'));
  return separatorIndex === -1 ? 0 : value.trim().length - separatorIndex - 1;
}

function getTodayInMoscowIsoDate(now = new Date()) {
  const parts = new Intl.DateTimeFormat('en-US', {
    timeZone: 'Europe/Moscow',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(now);
  const byType = Object.fromEntries(parts.map((part) => [part.type, part.value]));
  return `${byType.year}-${byType.month}-${byType.day}`;
}

async function applyProblemDetails(
  response: Response,
  setErrors: (errors: FieldErrors) => void,
  setSubmitError: (message: string) => void,
) {
  const problem = await response.json().catch(() => null);
  if (problem?.errors && typeof problem.errors === 'object') {
    setErrors(problem.errors as FieldErrors);
    return;
  }

  setSubmitError(problem?.title ?? 'Заказ не удалось создать.');
}

function formatDate(value: string) {
  return new Intl.DateTimeFormat('ru-RU', { day: 'numeric', month: 'long', year: 'numeric' }).format(
    new Date(`${value}T00:00:00`),
  );
}

function formatDateTime(value: string) {
  return new Intl.DateTimeFormat('ru-RU', {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  }).format(new Date(value));
}

function formatWeight(value: number) {
  return `${new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 3 }).format(value)} кг`;
}
