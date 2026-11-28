import { describe, expect, it } from 'vitest';
import { normalizeCode, validateLogin } from './loginValidation';

describe('normalizeCode', () => {
  it('trims spaces and uppercases the code', () => {
    expect(normalizeCode('  a1 ')).toBe('A1');
  });
});

describe('validateLogin', () => {
  it('requires the password', () => {
    expect(validateLogin({ code: 'A1', password: '' }).password).toBe('Ingrese su contraseña.');
  });

  it('returns no errors for valid fields', () => {
    expect(validateLogin({ code: 'A1', password: 'x' })).toEqual({});
  });
});