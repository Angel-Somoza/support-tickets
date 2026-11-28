import {
  Alert,
  Button,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
  Typography
} from '@mui/material';
import type { TicketListItem } from '../../types/tickets';
import { useEditTicketViewModel } from './useEditTicketViewModel';

interface EditTicketDialogProps {
  ticket: TicketListItem;
  onClose: () => void;
  onDone: (message: string) => void;
}

export function EditTicketDialog({ ticket, onClose, onDone }: EditTicketDialogProps) {
  const vm = useEditTicketViewModel(ticket, onDone);

  return (
    <Dialog open onClose={vm.submitting ? undefined : onClose} maxWidth="sm" fullWidth aria-labelledby="edit-ticket-heading">
      <DialogTitle id="edit-ticket-heading">Editar ticket</DialogTitle>
      <DialogContent>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 2.5 }}>
          {ticket.ticketNumber}
        </Typography>

        {vm.loading && (
          <Stack alignItems="center" sx={{ py: 3 }}>
            <CircularProgress />
          </Stack>
        )}

        {vm.loadFailed && <Alert severity="error">No se pudo cargar el ticket.</Alert>}

        {vm.closed && !vm.loading && <Alert severity="info">Este ticket está cerrado.</Alert>}

        {!vm.loading && !vm.loadFailed && !vm.closed && (
          <Stack spacing={3} sx={{ pt: 1 }}>
            <TextField
              id="edit-ticket-title"
              label="Título"
              value={vm.title}
              onChange={(event) => vm.setTitle(event.target.value)}
              onBlur={() => vm.markTouched('title')}
              error={Boolean(vm.errors.title)}
              helperText={vm.errors.title}
              slotProps={{ htmlInput: { maxLength: 150 } }}
              required
            />
            <TextField
              id="edit-ticket-description"
              label="Descripción"
              value={vm.description}
              onChange={(event) => vm.setDescription(event.target.value)}
              onBlur={() => vm.markTouched('description')}
              error={Boolean(vm.errors.description)}
              helperText={vm.errors.description}
              slotProps={{ htmlInput: { maxLength: 4000 } }}
              multiline
              minRows={4}
              required
            />
          </Stack>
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
