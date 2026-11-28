import { EMAIL_PATTERN, validatePassword } from '../register-user/registerUserValidation';

export type EditUserField = 'fullName' | 'email' | 'area' | 'specialty' | 'password';

export interface EditUserFields {
  fullName: string;
  email: string;
  area: string;
  specialty: string;
  password: string;
  isActive: boolean;
}

export type EditUserErrors = Partial<Record<EditUserField, string>>;

function lengthBetween(value: string, min: number, max: number): boolean {
  return value.length >= min && value.length <= max;
}

export function validateEditUser(fields: EditUserFields, isTechnician: boolean): EditUserErrors {
  const errors: EditUserErrors = {};
  const email = fields.email.trim();

  if (!lengthBetween(fields.fullName.trim(), 3, 100)) {
    errors.fullName = 'Ingrese el nombre completo.';
  }

  if (!email) {
    errors.email = 'Ingrese el correo electrónico.';
  } else if (email.length > 150 || !EMAIL_PATTERN.test(email)) {
    errors.email = 'Ingrese un correo válido.';
  }

  if (!lengthBetween(fields.area.trim(), 2, 80)) {
    errors.area = 'Ingrese el área.';
  }

  if (isTechnician && !lengthBetween(fields.specialty.trim(), 2, 80)) {
    errors.specialty = 'Ingrese la especialidad.';
  }

  if (fields.password) {
    const passwordError = validatePassword(fields.password);
    if (passwordError) {
      errors.password = passwordError;
    }
  }

  return errors;
}
