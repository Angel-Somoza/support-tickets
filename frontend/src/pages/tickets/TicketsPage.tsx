import {
  Alert,
  Box,
  Button,
  Card,
  Checkbox,
  Chip,
  CircularProgress,
  FormControlLabel,
  IconButton,
  InputAdornment,
  LinearProgress,
  MenuItem,
  Snackbar,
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
import AssignmentIndOutlined from '@mui/icons-material/AssignmentIndOutlined';
import EditOutlined from '@mui/icons-material/EditOutlined';
import HistoryOutlined from '@mui/icons-material/HistoryOutlined';
import SearchOutlined from '@mui/icons-material/SearchOutlined';
import SyncAltOutlined from '@mui/icons-material/SyncAltOutlined';
import { useAuth } from '../../auth/useAuth';
import { formatDate } from '../../utils/format';
import { AssignTechnicianDialog } from './AssignTechnicianDialog';
import { ChangeStatusDialog } from './ChangeStatusDialog';
import { EditTicketDialog } from './EditTicketDialog';
import { TicketHistoryDialog } from './TicketHistoryDialog';
import { STATUS_OPTIONS, statusColor } from './ticketStatus';
import { useTicketsViewModel } from './useTicketsViewModel';

export function TicketsPage() {
  const { user } = useAuth();
  const vm = useTicketsViewModel();
  const isAdmin = user?.role === 'Administrator';
  const isRequester = user?.role === 'Requester';
  const columnCount = isAdmin ? 8 : 7;

  return (
    <Box>
      <Typography component="h1" variant="h5" sx={{ mb: 3 }}>
        {isAdmin ? 'Tickets' : 'Mis tickets'}
      </Typography>

      <Card variant="outlined">
        <Box
          sx={{
            p: 2.5,
            display: 'grid',
            gap: 2,
            alignItems: 'center',
            gridTemplateColumns: { xs: '1fr', md: isAdmin ? '2fr 1fr auto' : '2fr 1fr' }
          }}
        >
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
          <TextField select label="Estado" value={vm.status} onChange={(event) => vm.setStatus(event.target.value)}>
            <MenuItem value="">Todos</MenuItem>
            {STATUS_OPTIONS.map((option) => (
              <MenuItem key={option.id} value={option.id}>
                {option.label}
              </MenuItem>
            ))}
          </TextField>
          {isAdmin && (
            <FormControlLabel
              control={<Checkbox checked={vm.unassigned} onChange={(event) => vm.setUnassigned(event.target.checked)} />}
              label="Sin técnico"
            />
          )}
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
            No se pudieron cargar los tickets.
          </Alert>
        )}

        {vm.loading && vm.tickets.length > 0 && <LinearProgress />}

        {vm.loading && vm.tickets.length === 0 ? (
          <Box sx={{ display: 'flex', justifyContent: 'center', py: 6 }}>
            <CircularProgress />
          </Box>
        ) : (
          <TableContainer>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>Número</TableCell>
                  <TableCell>Título</TableCell>
                  {!isRequester && <TableCell>Solicitante</TableCell>}
                  <TableCell>Estado</TableCell>
                  {(isAdmin || isRequester) && <TableCell>Técnico</TableCell>}
                  <TableCell>Días</TableCell>
                  <TableCell>Creado</TableCell>
                  <TableCell align="right">Acciones</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {vm.tickets.map((ticket) => (
                  <TableRow key={ticket.id} hover>
                    <TableCell sx={{ fontWeight: 600, whiteSpace: 'nowrap' }}>{ticket.ticketNumber}</TableCell>
                    <TableCell sx={{ minWidth: 200 }}>{ticket.title}</TableCell>
                    {!isRequester && (
                      <TableCell>
                        <Typography variant="body2">{ticket.requesterName}</Typography>
                        <Typography variant="caption" color="text.secondary">
                          {ticket.requesterArea}
                        </Typography>
                      </TableCell>
                    )}
                    <TableCell>
                      <Chip size="small" label={ticket.status} color={statusColor(ticket.statusId)} />
                    </TableCell>
                    {(isAdmin || isRequester) && <TableCell>{ticket.technicianName ?? 'Sin asignar'}</TableCell>}
                    <TableCell>{ticket.daysOpen}</TableCell>
                    <TableCell sx={{ whiteSpace: 'nowrap' }}>{formatDate(ticket.createdAt)}</TableCell>
                    <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                      {isAdmin && (
                        <Tooltip title="Editar ticket">
                          <IconButton
                            aria-label={`Editar ticket ${ticket.ticketNumber}`}
                            onClick={() => vm.openEdit(ticket)}
                          >
                            <EditOutlined fontSize="small" />
                          </IconButton>
                        </Tooltip>
                      )}
                      {isAdmin && (
                        <Tooltip title="Asignar técnico">
                          <IconButton
                            aria-label={`Asignar técnico ${ticket.ticketNumber}`}
                            onClick={() => vm.openAssign(ticket)}
                          >
                            <AssignmentIndOutlined fontSize="small" />
                          </IconButton>
                        </Tooltip>
                      )}
                      {!isRequester && (
                        <Tooltip title="Cambiar estado">
                          <IconButton
                            aria-label={`Cambiar estado ${ticket.ticketNumber}`}
                            onClick={() => vm.openStatus(ticket)}
                          >
                            <SyncAltOutlined fontSize="small" />
                          </IconButton>
                        </Tooltip>
                      )}
                      <Tooltip title="Ver historial">
                        <IconButton
                          aria-label={`Ver historial ${ticket.ticketNumber}`}
                          onClick={() => vm.openHistory(ticket)}
                        >
                          <HistoryOutlined fontSize="small" />
                        </IconButton>
                      </Tooltip>
                    </TableCell>
                  </TableRow>
                ))}
                {!vm.loading && !vm.failed && vm.tickets.length === 0 && (
                  <TableRow>
                    <TableCell colSpan={columnCount} align="center" sx={{ py: 5, color: 'text.secondary' }}>
                      No se encontraron tickets.
                    </TableCell>
                  </TableRow>
                )}
              </TableBody>
            </Table>
          </TableContainer>
        )}
      </Card>

      {vm.editTarget && <EditTicketDialog ticket={vm.editTarget} onClose={vm.closeEdit} onDone={vm.finishAction} />}
      {vm.assignTarget && (
        <AssignTechnicianDialog ticket={vm.assignTarget} onClose={vm.closeAssign} onDone={vm.finishAction} />
      )}
      {vm.statusTarget && (
        <ChangeStatusDialog ticket={vm.statusTarget} onClose={vm.closeStatus} onDone={vm.finishAction} />
      )}
      {vm.historyTarget && <TicketHistoryDialog ticket={vm.historyTarget} onClose={vm.closeHistory} />}

      <Snackbar
        open={vm.notice !== null}
        autoHideDuration={4000}
        onClose={() => vm.dismissNotice()}
        message={vm.notice ?? ''}
      />
    </Box>
  );
}
