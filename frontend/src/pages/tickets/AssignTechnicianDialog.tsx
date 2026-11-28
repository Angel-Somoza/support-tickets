import {
  Alert,
  Button,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  MenuItem,
  TextField,
  Typography
} from '@mui/material';
import type { TicketListItem } from '../../types/tickets';
import { useAssignTechnicianViewModel } from './useAssignTechnicianViewModel';

interface AssignTechnicianDialogProps {
  ticket: TicketListItem;
  onClose: () => void;
  onDone: (message: string) => void;
}

export function AssignTechnicianDialog({ ticket, onClose, onDone }: AssignTechnicianDialogProps) {
  const vm = useAssignTechnicianViewModel(ticket, onDone);

  return (
    <Dialog open onClose={vm.submitting ? undefined : onClose} maxWidth="xs" fullWidth aria-labelledby="assign-title">
      <DialogTitle id="assign-title">Asignar técnico</DialogTitle>
      <DialogContent>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 2.5 }}>
          {ticket.ticketNumber} · {ticket.title}
        </Typography>

        {vm.closed ? (
          <Alert severity="info">Este ticket está cerrado.</Alert>
        ) : (
          <TextField
            select
            fullWidth
            label="Técnico"
            value={vm.selectedId}
            onChange={(event) => vm.setSelectedId(event.target.value)}
            disabled={vm.loading}
          >
            {vm.technicians.map((technician) => (
              <MenuItem key={technician.id} value={String(technician.id)}>
                {technician.fullName} · {technician.specialty} ({technician.openTickets} abiertos)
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
