import { describe, expect, it } from 'vitest';
import { validateEditUser, type EditUserFields } from './editUserValidation';

const VALID: EditUserFields = {
  fullName: 'Maria Lopez',
  email: 'maria@empresa.com',
  area: 'Ventas',
  specialty: '',
  password: '',
  isActive: true
};

describe('validateEditUser', () => {
  it('accepts valid data without a new password', () => {
    expect(validateEditUser(VALID, false)).toEqual({});
  });

  it('reports the empty required fields', () => {
    const errors = validateEditUser({ ...VALID, fullName: '', email: '', area: '' }, false);
    expect(Object.keys(errors).sort()).toEqual(['area', 'email', 'fullName']);
  });

  it('requires the specialty only for technicians', () => {
    expect(validateEditUser(VALID, true).specialty).toBe('Ingrese la especialidad.');
    expect(validateEditUser({ ...VALID, specialty: 'Redes' }, true).specialty).toBeUndefined();
    expect(validateEditUser(VALID, false).specialty).toBeUndefined();
  });

  it('validates the password only when one is typed', () => {
    expect(validateEditUser({ ...VALID, password: 'corta' }, false).password).toBe(
      'La contraseña no cumple los requisitos.'
    );
    expect(validateEditUser({ ...VALID, password: 'Clave#Segura1' }, false).password).toBeUndefined();
  });

  it('rejects a malformed email', () => {
    expect(validateEditUser({ ...VALID, email: 'maria@' }, false).email).toBe('Ingrese un correo válido.');
  });
});
