import { useParams } from 'react-router-dom';
import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  CircularProgress,
  FormControlLabel,
  IconButton,
  InputAdornment,
  Stack,
  Switch,
  TextField,
  Typography
} from '@mui/material';
import VisibilityOffOutlined from '@mui/icons-material/VisibilityOffOutlined';
import VisibilityOutlined from '@mui/icons-material/VisibilityOutlined';
import { ErrorDialog } from '../../components/ErrorDialog';
import { SuccessDialog } from '../../components/SuccessDialog';
import { ROLE_LABELS } from '../../auth/roles';
import { useEditUserViewModel } from './useEditUserViewModel';

export function EditUserPage() {
  const params = useParams();
  const vm = useEditUserViewModel(Number(params.id));

  if (vm.loadState === 'loading') {
    return (
      <Box sx={{ display: 'flex', justifyContent: 'center', py: 8 }}>
        <CircularProgress />
      </Box>
    );
  }

  if (vm.loadState !== 'ready' || !vm.user) {
    return (
      <Box sx={{ maxWidth: 560 }}>
        <Alert severity="error" sx={{ mb: 2 }}>
          {vm.loadState === 'notFound' ? 'No se encontró el usuario.' : 'No se pudo cargar el usuario.'}
        </Alert>
        <Button variant="outlined" onClick={vm.goBack}>
          Volver
        </Button>
      </Box>
    );
  }

  return (
    <Box sx={{ maxWidth: 760 }}>
      <Typography component="h1" variant="h5" sx={{ mb: 3 }}>
        Editar usuario
      </Typography>

      <Card variant="outlined">
        <CardContent sx={{ p: { xs: 2.5, md: 4 } }}>
          <Box component="form" onSubmit={vm.submit} noValidate>
            <Stack spacing={3}>
              <Box sx={{ display: 'grid', gap: 3, gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' } }}>
                <TextField label="Código" value={vm.user.code} disabled />
                <TextField label="Rol" value={ROLE_LABELS[vm.user.role]} disabled />

                <TextField
                  id="edit-full-name"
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
                  id="edit-email"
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
                  id="edit-area"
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

                {vm.isTechnician && (
                  <TextField
                    id="edit-specialty"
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
                  id="edit-password"
                  label="Nueva contraseña"
                  type={vm.showPassword ? 'text' : 'password'}
                  value={vm.fields.password}
                  onChange={(event) => vm.setField('password', event.target.value)}
                  onBlur={() => vm.markTouched('password')}
                  error={Boolean(vm.errors.password)}
                  helperText={vm.errors.password ?? 'Déjela vacía si no desea cambiarla.'}
                  autoComplete="new-password"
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

              <FormControlLabel
                control={
                  <Switch
                    checked={vm.fields.isActive}
                    onChange={(event) => vm.setActive(event.target.checked)}
                    disabled={vm.isOwnAccount}
                  />
                }
                label="Usuario activo"
              />

              <Stack direction="row" spacing={2}>
                <Button
                  type="submit"
                  variant="contained"
                  size="large"
                  disabled={vm.submitting}
                  startIcon={vm.submitting ? <CircularProgress size={18} color="inherit" /> : undefined}
                >
                  {vm.submitting ? 'Guardando...' : 'Guardar cambios'}
                </Button>
                <Button variant="outlined" size="large" onClick={vm.goBack} disabled={vm.submitting}>
                  Cancelar
                </Button>
              </Stack>
            </Stack>
          </Box>
        </CardContent>
      </Card>

      <SuccessDialog
        open={vm.saved}
        title="Cambios guardados"
        message="Los datos del usuario se actualizaron."
        onClose={vm.goBack}
      />
      <ErrorDialog
        open={vm.errorMessage !== null}
        title="No se pudo guardar"
        message={vm.errorMessage ?? ''}
        onClose={vm.dismissError}
      />
    </Box>
  );
}
