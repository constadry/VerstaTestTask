import { describe, expect, test } from 'vitest';
import { parseCargoWeightInput, validateForm } from './App';

const validForm = {
  senderCity: 'Санкт-Петербург',
  senderAddress: 'Невский проспект, 1',
  recipientCity: 'Москва',
  recipientAddress: 'Тверская улица, 10',
  cargoWeightKg: '12,5',
  pickupDate: '2026-08-12',
};

describe('Create order client validation', () => {
  test('accepts a localized decimal comma and parses it for API payloads', () => {
    expect(parseCargoWeightInput('12,5')).toBe(12.5);
    expect(validateForm(validForm, '2026-08-11')).toEqual({});
  });

  test('matches server-side length, weight precision and pickup date rules', () => {
    const errors = validateForm(
      {
        ...validForm,
        senderCity: 'А',
        senderAddress: 'дом',
        cargoWeightKg: '12,1234',
        pickupDate: '2026-08-10',
      },
      '2026-08-11',
    );

    expect(errors.senderCity).toMatch(/от 2 до 100/i);
    expect(errors.senderAddress).toMatch(/от 5 до 250/i);
    expect(errors.cargoWeightKg).toMatch(/не больше 3/i);
    expect(errors.pickupDate).toMatch(/прошлом/i);
  });
});
