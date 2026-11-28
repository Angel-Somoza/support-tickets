import {
  Alert,
  Button,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  MenuItem,
  Stack,
  TextField,
  Typography
} from '@mui/material';
import type { TicketListItem } from '../../types/tickets';
import { statusColor } from './ticketStatus';
import { useChangeStatusViewModel } from './useChangeStatusViewModel';

interface ChangeStatusDialogProps {
  ticket: TicketListItem;
  onClose: () => void;
  onDone: (message: string) => void;
}

export function ChangeStatusDialog({ ticket, onClose, onDone }: ChangeStatusDialogProps) {
  const vm = useChangeStatusViewModel(ticket, onDone);

  return (
    <Dialog open onClose={vm.submitting ? undefined : onClose} maxWidth="xs" fullWidth aria-labelledby="status-title">
      <DialogTitle id="status-title">Cambiar estado</DialogTitle>
      <DialogContent>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 1.5 }}>
          {ticket.ticketNumber} · {ticket.title}
        </Typography>
        <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 2.5 }}>
          <Typography variant="body2">Estado actual:</Typography>
          <Chip size="small" label={ticket.status} color={statusColor(ticket.statusId)} />
        </Stack>

        {vm.blockedMessage ? (
          <Alert severity="info">{vm.blockedMessage}</Alert>
        ) : (
          <TextField
            select
            fullWidth
            label="Nuevo estado"
            value={vm.selectedId}
            onChange={(event) => vm.setSelectedId(event.target.value)}
            disabled={vm.loading}
          >
            {vm.options.map((option) => (
              <MenuItem key={option.id} value={String(option.id)}>
                {option.name}
              </MenuItem>
            ))}
          </TextField>
        )}

        {vm.errorMessage && (
          <Alert severity="error" sx={{ mt: 2 }}>
            {vm.errorMessage}
          </Alert>
        )}
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2 }}>
        <Button onClick={onClose} disabled={vm.submitting}>
          Cancelar
        </Button>
        <Button
          variant="contained"
          onClick={vm.submit}
          disabled={!vm.canSubmit}
          startIcon={vm.submitting ? <CircularProgress size={16} color="inherit" /> : undefined}
        >
          Guardar
        </Button>
      </DialogActions>
    </Dialog>
  );
}
