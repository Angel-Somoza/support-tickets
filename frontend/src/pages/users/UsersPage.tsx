import { useNavigate } from 'react-router-dom';
import {
  Alert,
  Box,
  Button,
  Card,
  Chip,
  CircularProgress,
  IconButton,
  InputAdornment,
  MenuItem,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  Tooltip,
  Typography
} from '@mui/material';
import EditOutlined from '@mui/icons-material/EditOutlined';
import SearchOutlined from '@mui/icons-material/SearchOutlined';
import { ROLE_LABELS } from '../../auth/roles';
import type { UserRole } from '../../types/auth';
import type { UserFilters } from '../../types/users';
import { useUsersViewModel } from './useUsersViewModel';

const ROLE_OPTIONS: UserRole[] = ['Administrator', 'Technician', 'Requester'];

export function UsersPage() {
  const vm = useUsersViewModel();
  const navigate = useNavigate();

  return (
    <Box>
      <Typography component="h1" variant="h5" sx={{ mb: 3 }}>
        Usuarios
      </Typography>

      <Card variant="outlined">
        <Box sx={{ p: 2.5, display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', md: '2fr 1fr 1fr' } }}>
          <TextField
            label="Buscar"
            value={vm.searchInput}
            onChange={(event) => vm.setSearchInput(event.target.value)}
            slotProps={{
              htmlInput: { maxLength: 100 },
              input: {
                startAdornment: (
                  <InputAdornment position="start">
                    <SearchOutlined fontSize="small" />
                  </InputAdornment>
                )
              }
            }}
          />
          <TextField
            select
            label="Rol"
            value={vm.role}
            onChange={(event) => vm.setRole(event.target.value as UserFilters['role'])}
          >
            <MenuItem value="">Todos</MenuItem>
            {ROLE_OPTIONS.map((role) => (
              <MenuItem key={role} value={role}>
                {ROLE_LABELS[role]}
              </MenuItem>
            ))}
          </TextField>
          <TextField
            select
            label="Estado"
            value={vm.status}
            onChange={(event) => vm.setStatus(event.target.value as UserFilters['status'])}
          >
            <MenuItem value="">Todos</MenuItem>
            <MenuItem value="active">Activos</MenuItem>
            <MenuItem value="inactive">Inactivos</MenuItem>
          </TextField>
        </Box>

        {vm.failed && (
          <Alert
            severity="error"
            sx={{ mx: 2.5, mb: 2.5 }}
            action={
              <Button color="inherit" size="small" onClick={vm.reload}>
                Reintentar
              </Button>
            }
          >
            No se pudieron cargar los usuarios.
          </Alert>
        )}

        {vm.loading && vm.users.length === 0 ? (
          <Box sx={{ display: 'flex', justifyContent: 'center', py: 6 }}>
            <CircularProgress />
          </Box>
        ) : (
          <TableContainer>
            <Table size="medium">
              <TableHead>
                <TableRow>
                  <TableCell>Código</TableCell>
                  <TableCell>Nombre</TableCell>
                  <TableCell>Correo</TableCell>
                  <TableCell>Área</TableCell>
                  <TableCell>Rol</TableCell>
                  <TableCell>Especialidad</TableCell>
                  <TableCell>Estado</TableCell>
                  <TableCell align="right">Acciones</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {vm.users.map((user) => (
                  <TableRow key={user.id} hover>
                    <TableCell sx={{ fontWeight: 600 }}>{user.code}</TableCell>
                    <TableCell>{user.fullName}</TableCell>
                    <TableCell>{user.email}</TableCell>
                    <TableCell>{user.area}</TableCell>
                    <TableCell>{ROLE_LABELS[user.role]}</TableCell>
                    <TableCell>{user.specialty ?? '—'}</TableCell>
                    <TableCell>
                      <Chip
                        size="small"
                        label={user.isActive ? 'Activo' : 'Inactivo'}
                        color={user.isActive ? 'success' : 'default'}
                        variant={user.isActive ? 'filled' : 'outlined'}
                      />
                    </TableCell>
                    <TableCell align="right">
                      <Tooltip title="Editar">
                        <IconButton
                          aria-label={`Editar ${user.fullName}`}
                          onClick={() => navigate(`/admin/usuarios/${user.id}/editar`)}
                        >
                          <EditOutlined fontSize="small" />
                        </IconButton>
                      </Tooltip>
                    </TableCell>
                  </TableRow>
                ))}
                {!vm.loading && !vm.failed && vm.users.length === 0 && (
                  <TableRow>
                    <TableCell colSpan={8} align="center" sx={{ py: 5, color: 'text.secondary' }}>
                      No se encontraron usuarios.
                    </TableCell>
                  </TableRow>
                )}
              </TableBody>
            </Table>
          </TableContainer>
        )}
      </Card>
    </Box>
  );
}
