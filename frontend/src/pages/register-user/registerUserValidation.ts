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
    return 'Ingrese la contraseña inicial.';
  }
  if (!lengthBetween(password, 10, 128)) {
    return 'La contraseña debe tener entre 10 y 128 caracteres.';
  }
  if (!/\p{Ll}/u.test(password)) {
    return 'La contraseña debe incluir al menos una letra minúscula.';
  }
  if (!/\p{Lu}/u.test(password)) {
    return 'La contraseña debe incluir al menos una letra mayúscula.';
  }
  if (!/\p{Nd}/u.test(password)) {
    return 'La contraseña debe incluir al menos un número.';
  }
  if (!/[^\p{L}\p{Nd}]/u.test(password)) {
    return 'La contraseña debe incluir al menos un símbolo.';
  }
  return undefined;
}

export function validateRegisterUser(fields: RegisterUserFields): RegisterUserErrors {
  const errors: RegisterUserErrors = {};
  const email = fields.email.trim();
  



  if (!email) {
    errors.email = 'Ingrese el correo electrónico.';
  } else if (email.length > 150 || !EMAIL_PATTERN.test(email)) {
    errors.email = 'Ingrese un correo electrónico válido.';
  }

  

  if (!fields.role) {
    errors.role = 'Seleccione un rol.';
  }

  const passwordError = validatePassword(fields.password);
  if (passwordError) {
    errors.password = passwordError;
  }

  return errors;
}

const SERVER_ERROR_PREFIXES: Array<[string, RegisterUserField]> = [
  ['El nombre', 'fullName'],
  ['El correo', 'email'],
  ['El área', 'area'],
  ['El rol', 'role'],
  ['La contraseña', 'password'],
  ['La especialidad', 'specialty']
];

export function mapServerErrors(messages: string[]): { fieldErrors: RegisterUserErrors; unmatched: string[] } {
  const fieldErrors: RegisterUserErrors = {};
  const unmatched: string[] = [];

  for (const message of messages) {
    const match = SERVER_ERROR_PREFIXES.find(([prefix]) => message.startsWith(prefix));
    if (!match) {
      unmatched.push(message);
      continue;
    }
    const field = match[1];
    fieldErrors[field] = fieldErrors[field] ? `${fieldErrors[field]} ${message}` : message;
  }

  return { fieldErrors, unmatched };
}
