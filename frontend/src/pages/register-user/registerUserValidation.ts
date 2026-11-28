import type { UserRole } from '../../types/auth';

export const EMAIL_PATTERN = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;

export type RegisterUserField = 'fullName' | 'email' | 'area' | 'role' | 'specialty' | 'password';

export interface RegisterUserFields {
  fullName: string;
  email: string;
  area: string;
  role: UserRole | '';
  specialty: string;
  password: string;
}

export type RegisterUserErrors = Partial<Record<RegisterUserField, string>>;

export const EMPTY_FORM: RegisterUserFields = {
  fullName: '',
  email: '',
  area: '',
  role: '',
  specialty: '',
  password: ''
};

function lengthBetween(value: string, min: number, max: number): boolean {
  return value.length >= min && value.length <= max;
}

export function validatePassword(password: string): string | undefined {
  if (!password) {
    return 'Ingrese la contraseña.';
  }
  const valid =
    lengthBetween(password, 10, 128) &&
    /\p{Ll}/u.test(password) &&
    /\p{Lu}/u.test(password) &&
    /\p{Nd}/u.test(password) &&
    /[^\p{L}\p{Nd}]/u.test(password);
  return valid ? undefined : 'La contraseña no cumple los requisitos.';
}

export function validateRegisterUser(fields: RegisterUserFields): RegisterUserErrors {
  const errors: RegisterUserErrors = {};
  const fullName = fields.fullName.trim();
  const email = fields.email.trim();
  const area = fields.area.trim();
  const specialty = fields.specialty.trim();

  if (!lengthBetween(fullName, 3, 100)) {
    errors.fullName = 'Ingrese el nombre completo.';
  }

  if (!email) {
    errors.email = 'Ingrese el correo electrónico.';
  } else if (email.length > 150 || !EMAIL_PATTERN.test(email)) {
    errors.email = 'Ingrese un correo válido.';
  }

  if (!lengthBetween(area, 2, 80)) {
    errors.area = 'Ingrese el área.';
  }

  if (!fields.role) {
    errors.role = 'Seleccione un rol.';
  }

  if (fields.role === 'Technician' && !lengthBetween(specialty, 2, 80)) {
    errors.specialty = 'Ingrese la especialidad.';
  }

  const passwordError = validatePassword(fields.password);
  if (passwordError) {
    errors.password = passwordError;
  }

  return errors;
}
