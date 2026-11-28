import { Box, Button, CircularProgress, IconButton, InputAdornment, Stack, TextField, Typography } from '@mui/material';
import VisibilityOffOutlined from '@mui/icons-material/VisibilityOffOutlined';
import VisibilityOutlined from '@mui/icons-material/VisibilityOutlined';
import { BrandLogo } from '../../components/BrandLogo';
import { ErrorDialog } from '../../components/ErrorDialog';
import { LoginArtwork } from './LoginArtwork';
import { useLoginViewModel } from './useLoginViewModel';

export function LoginPage() {
  const vm = useLoginViewModel();

  return (
    <Box
      sx={{
        minHeight: '100vh',
        display: 'grid',
        gridTemplateColumns: { xs: '1fr', md: 'minmax(440px, 1fr) 1.1fr' },
        bgcolor: 'background.paper'
      }}
    >
      <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'center', px: { xs: 3, sm: 6 }, py: 6 }}>
        <Box component="form" onSubmit={vm.submit} noValidate sx={{ width: '100%', maxWidth: 400 }}>
          <Stack spacing={3}>
            <BrandLogo size={56} />

            <Box>
              <Typography component="h1" variant="h4" gutterBottom>
                Bienvenido
              </Typography>
              <Typography variant="body2" color="text.secondary">
                Ingrese su código de usuario y su contraseña para acceder al sistema de tickets.
              </Typography>
            </Box>

            <TextField
              id="login-code"
              label="Código de usuario"
              value={vm.code}
              onChange={(event) => vm.setCode(event.target.value)}
              onBlur={() => vm.markTouched('code')}
              error={Boolean(vm.errors.code)}
              helperText={vm.errors.code}
              autoComplete="username"
              autoFocus
              required
              slotProps={{ htmlInput: { maxLength: 12, autoCapitalize: 'characters', spellCheck: false } }}
            />

            <TextField
              id="login-password"
              label="Contraseña"
              type={vm.showPassword ? 'text' : 'password'}
              value={vm.password}
              onChange={(event) => vm.setPassword(event.target.value)}
              onBlur={() => vm.markTouched('password')}
              error={Boolean(vm.errors.password)}
              helperText={vm.errors.password}
              autoComplete="current-password"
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

            <Button
              type="submit"
              variant="contained"
              size="large"
              fullWidth
              disabled={vm.submitting}
              startIcon={vm.submitting ? <CircularProgress size={18} color="inherit" /> : undefined}
              sx={{ py: 1.4 }}
            >
              {vm.submitting ? 'Ingresando...' : 'Ingresar'}
            </Button>

            <Typography variant="body2" color="text.secondary" align="center">
              ¿Problemas para ingresar? Comuníquese con el administrador del sistema.
            </Typography>
          </Stack>
        </Box>
      </Box>

      <Box
        sx={{
          display: { xs: 'none', md: 'flex' },
          position: 'relative',
          overflow: 'hidden',
          alignItems: 'flex-end',
          p: 6,
          minHeight: '100vh'
        }}
      >
        <LoginArtwork />
        <Box sx={{ position: 'relative', color: '#FFFFFF', maxWidth: 440 }}>
          <Typography variant="h4" component="p" sx={{ mb: 1.5 }}>
            Soporte interno, ordenado y a tiempo.
          </Typography>
          <Typography variant="body1" sx={{ opacity: 0.82 }}>
            Registre, asigne y dé seguimiento a cada ticket en un solo lugar.
          </Typography>
        </Box>
      </Box>

      <ErrorDialog
        open={vm.errorMessage !== null}
        title="No se pudo iniciar sesión"
        message={vm.errorMessage ?? ''}
        onClose={vm.dismissError}
      />
    </Box>
  );
}
