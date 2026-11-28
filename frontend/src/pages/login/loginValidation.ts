export const USER_CODE_PATTERN = /^[ATU][1-9][0-9]*$/;

export interface LoginFields {
  code: string;
  password: string;
}

export interface LoginFieldErrors {
  code?: string;
  password?: string;
}

export function normalizeCode(value: string): string {
  return value.trim().toUpperCase();
}

export function validateLogin(fields: LoginFields): LoginFieldErrors {
  const errors: LoginFieldErrors = {};



  if (!fields.password) {
    errors.password = 'Ingrese su contraseña.';
  }

  return errors;
}
