import { describe, expect, it } from 'vitest';
import {
  EMPTY_FORM,
  validatePassword,
  validateRegisterUser,
  type RegisterUserFields
} from './registerUserValidation';

const VALID: RegisterUserFields = {
  fullName: 'Maria Lopez',
  email: 'maria@empresa.com',
  area: 'Ventas',
  role: 'Requester',
  specialty: '',
  password: 'Clave#Segura1'
};

describe('validateRegisterUser', () => {
  it('accepts a valid requester', () => {
    expect(validateRegisterUser(VALID)).toEqual({});
  });

  it('reports every field of an empty form except the specialty', () => {
    const errors = validateRegisterUser(EMPTY_FORM);
    expect(Object.keys(errors).sort()).toEqual(['area', 'email', 'fullName', 'password', 'role']);
  });

  it('requires the specialty only for technicians', () => {
    expect(validateRegisterUser({ ...VALID, role: 'Technician' }).specialty).toBeDefined();
    expect(validateRegisterUser({ ...VALID, role: 'Technician', specialty: 'Redes' }).specialty).toBeUndefined();
    expect(validateRegisterUser({ ...VALID, role: 'Administrator' }).specialty).toBeUndefined();
  });

  it('checks the length limits', () => {
    expect(validateRegisterUser({ ...VALID, fullName: 'Ab' }).fullName).toBeDefined();
    expect(validateRegisterUser({ ...VALID, fullName: 'a'.repeat(101) }).fullName).toBeDefined();
    expect(validateRegisterUser({ ...VALID, area: 'A' }).area).toBeDefined();
    expect(validateRegisterUser({ ...VALID, area: 'a'.repeat(81) }).area).toBeDefined();
    expect(validateRegisterUser({ ...VALID, email: `${'a'.repeat(145)}@x.com` }).email).toBeDefined();
  });

  it('rejects malformed emails', () => {
    for (const email of ['maria', 'maria@', 'maria@empresa', 'ma ria@empresa.com']) {
      expect(validateRegisterUser({ ...VALID, email }).email).toBeDefined();
    }
  });

  it('ignores surrounding spaces', () => {
    expect(validateRegisterUser({ ...VALID, fullName: '  Maria Lopez  ', area: ' Ventas ' })).toEqual({});
  });
});

describe('validatePassword', () => {
  it('asks for the password when it is empty', () => {
    expect(validatePassword('')).toBe('Ingrese la contraseña.');
  });

  it.each([
    'Aa1#aaa',
    'A'.repeat(10) + '1#',
    'a'.repeat(10) + '1#',
    'Aa#' + 'a'.repeat(10),
    'Aa1' + 'a'.repeat(10),
    'Aa1#' + 'a'.repeat(125)
  ])('rejects %j', (password) => {
    expect(validatePassword(password)).toBe('La contraseña no cumple los requisitos.');
  });

  it('accepts a compliant password', () => {
    expect(validatePassword('Clave#Segura1')).toBeUndefined();
  });
});
