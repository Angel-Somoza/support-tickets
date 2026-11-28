import {
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  List,
  ListItem,
  ListItemText,
  Stack,
  Typography
} from '@mui/material';
import type { TicketListItem } from '../../types/tickets';
import { formatDateTime } from '../../utils/format';
import { describeEntry } from './ticketHistoryText';
import { statusColor } from './ticketStatus';
import { useTicketHistoryViewModel } from './useTicketHistoryViewModel';

interface TicketHistoryDialogProps {
  ticket: TicketListItem;
  onClose: () => void;
}

export function TicketHistoryDialog({ ticket, onClose }: TicketHistoryDialogProps) {
  const vm = useTicketHistoryViewModel(ticket);

  return (
    <Dialog open onClose={onClose} maxWidth="sm" fullWidth scroll="paper" aria-labelledby="history-title">
      <DialogTitle id="history-title">Historial de {ticket.ticketNumber}</DialogTitle>
      <DialogContent dividers>
        <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 2 }}>
          <Typography variant="body2" color="text.secondary" sx={{ flexGrow: 1 }}>
            {ticket.title}
          </Typography>
          <Chip size="small" label={ticket.status} color={statusColor(ticket.statusId)} />
        </Stack>

        {vm.loading && (
          <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}>
            <CircularProgress />
          </Box>
        )}

        {vm.errorMessage && <Alert severity="error">{vm.errorMessage}</Alert>}

        {!vm.loading && !vm.errorMessage && vm.entries.length === 0 && (
          <Typography color="text.secondary">Este ticket aún no tiene movimientos.</Typography>
        )}

        <List disablePadding>
          {vm.entries.map((entry, index) => (
            <Box key={entry.id}>
              {index > 0 && <Divider component="li" />}
              <ListItem disableGutters>
                <ListItemText
                  primary={describeEntry(entry)}
                  secondary={`${entry.changedBy ?? 'Sistema'} · ${formatDateTime(entry.changedAt)}`}
                  slotProps={{ primary: { fontWeight: 600, fontSize: 14 } }}
                />
              </ListItem>
            </Box>
          ))}
        </List>
      </DialogContent>
      <DialogActions sx={{ px: 3, py: 2 }}>
        <Button variant="contained" onClick={onClose}>
          Cerrar
        </Button>
      </DialogActions>
    </Dialog>
  );
}
