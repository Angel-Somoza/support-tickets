import { describe, expect, it } from 'vitest';
import { normalizeCode, validateLogin } from './loginValidation';

describe('normalizeCode', () => {
  it('trims spaces and uppercases the code', () => {
    expect(normalizeCode('  a1 ')).toBe('A1');
  });
});

describe('validateLogin', () => {
  it.each(['A1', 'T50', 'U100', 'a1', ' t7 '])('accepts the code %s', (code) => {
    expect(validateLogin({ code, password: 'secret' }).code).toBeUndefined();
  });

  it.each(['A0', 'A01', 'X1', 'A', '1', 'AA1', 'A1B', 'A-1'])('rejects the code %s', (code) => {
    expect(validateLogin({ code, password: 'secret' }).code).toBeDefined();
  });

  it('requires the code', () => {
    expect(validateLogin({ code: '   ', password: 'secret' }).code).toBe('Ingrese su código de usuario.');
  });

  it('requires the password', () => {
    expect(validateLogin({ code: 'A1', password: '' }).password).toBe('Ingrese su contraseña.');
  });

  it('returns no errors for valid fields', () => {
    expect(validateLogin({ code: 'A1', password: 'x' })).toEqual({});
  });

  it('returns both errors when both fields are empty', () => {
    const errors = validateLogin({ code: '', password: '' });
    expect(errors.code).toBeDefined();
    expect(errors.password).toBeDefined();
  });
});
