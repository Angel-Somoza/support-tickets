import {
  Box,
  Button,
  Card,
  CardContent,
  CircularProgress,
  IconButton,
  InputAdornment,
  MenuItem,
  Stack,
  TextField,
  Typography
} from '@mui/material';
import VisibilityOffOutlined from '@mui/icons-material/VisibilityOffOutlined';
import VisibilityOutlined from '@mui/icons-material/VisibilityOutlined';
import { ErrorDialog } from '../../components/ErrorDialog';
import { SuccessDialog } from '../../components/SuccessDialog';
import { ROLE_LABELS } from '../../auth/roles';
import type { UserRole } from '../../types/auth';
import { useRegisterUserViewModel } from './useRegisterUserViewModel';

const ROLE_OPTIONS: UserRole[] = ['Administrator', 'Technician', 'Requester'];

export function RegisterUserPage() {
  const vm = useRegisterUserViewModel();

  const successMessage = vm.createdUser
    ? `El usuario ${vm.createdUser.fullName} fue registrado con el código ${vm.createdUser.code}.`
    : '';

  return (
    <Box sx={{ maxWidth: 760 }}>
      <Typography component="h1" variant="h5" gutterBottom>
        Registrar usuario
      </Typography>
      <Typography color="text.secondary" sx={{ mb: 3 }}>
        Complete los datos de la persona. El sistema asigna el código automáticamente según el rol.
      </Typography>

      <Card variant="outlined">
        <CardContent sx={{ p: { xs: 2.5, md: 4 } }}>
          <Box component="form" onSubmit={vm.submit} noValidate>
            <Stack spacing={3}>
              <Box sx={{ display: 'grid', gap: 3, gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' } }}>
                <TextField
                  id="register-full-name"
                  label="Nombre completo"
                  value={vm.fields.fullName}
                  onChange={(event) => vm.setField('fullName', event.target.value)}
                  onBlur={() => vm.markTouched('fullName')}
                  error={Boolean(vm.errors.fullName)}
                  helperText={vm.errors.fullName}
                  autoComplete="off"
                  required
                  slotProps={{ htmlInput: { maxLength: 100 } }}
                />

                <TextField
                  id="register-email"
                  label="Correo electrónico"
                  type="email"
                  value={vm.fields.email}
                  onChange={(event) => vm.setField('email', event.target.value)}
                  onBlur={() => vm.markTouched('email')}
                  error={Boolean(vm.errors.email)}
                  helperText={vm.errors.email}
                  autoComplete="off"
                  required
                  slotProps={{ htmlInput: { maxLength: 150, spellCheck: false } }}
                />

                <TextField
                  id="register-area"
                  label="Área"
                  value={vm.fields.area}
                  onChange={(event) => vm.setField('area', event.target.value)}
                  onBlur={() => vm.markTouched('area')}
                  error={Boolean(vm.errors.area)}
                  helperText={vm.errors.area}
                  autoComplete="off"
                  required
                  slotProps={{ htmlInput: { maxLength: 80 } }}
                />

                <TextField
                  id="register-role"
                  select
                  label="Rol"
                  value={vm.fields.role}
                  onChange={(event) => vm.setField('role', event.target.value)}
                  onBlur={() => vm.markTouched('role')}
                  error={Boolean(vm.errors.role)}
                  helperText={vm.errors.role}
                  required
                >
                  {ROLE_OPTIONS.map((role) => (
                    <MenuItem key={role} value={role}>
                      {ROLE_LABELS[role]}
                    </MenuItem>
                  ))}
                </TextField>

                {vm.showSpecialty && (
                  <TextField
                    id="register-specialty"
                    label="Especialidad"
                    value={vm.fields.specialty}
                    onChange={(event) => vm.setField('specialty', event.target.value)}
                    onBlur={() => vm.markTouched('specialty')}
                    error={Boolean(vm.errors.specialty)}
                    helperText={vm.errors.specialty}
                    autoComplete="off"
                    required
                    slotProps={{ htmlInput: { maxLength: 80 } }}
                  />
                )}

                <TextField
                  id="register-password"
                  label="Contraseña inicial"
                  type={vm.showPassword ? 'text' : 'password'}
                  value={vm.fields.password}
                  onChange={(event) => vm.setField('password', event.target.value)}
                  onBlur={() => vm.markTouched('password')}
                  error={Boolean(vm.errors.password)}
                
                  autoComplete="new-password"
                  required
                  slotProps={{
                    htmlInput: { maxLength: 128 },
                    input: {
                      endAdornment: (
                        <InputAdornment position="end">
                          <IconButton
                            aria-label={vm.showPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'}
                            onClick={vm.toggleShowPassword}
                            onMouseDown={(event) => event.preventDefault()}
                            edge="end"
                          >
                            {vm.showPassword ? <VisibilityOffOutlined /> : <VisibilityOutlined />}
                          </IconButton>
                        </InputAdornment>
                      )
                    }
                  }}
                />
              </Box>

              <Box>
                <Button
                  type="submit"
                  variant="contained"
                  size="large"
                  disabled={vm.submitting}
                  startIcon={vm.submitting ? <CircularProgress size={18} color="inherit" /> : undefined}
                >
                  {vm.submitting ? 'Registrando...' : 'Registrar usuario'}
                </Button>
              </Box>
            </Stack>
          </Box>
        </CardContent>
      </Card>

      <SuccessDialog
        open={vm.createdUser !== null}
        title="Usuario registrado"
        message={successMessage}
        onClose={vm.dismissSuccess}
      />
      <ErrorDialog
        open={vm.errorMessage !== null}
        title="No se pudo registrar el usuario"
        message={vm.errorMessage ?? ''}
        onClose={vm.dismissError}
      />
    </Box>
  );
}
