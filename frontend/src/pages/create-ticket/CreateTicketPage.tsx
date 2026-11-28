import { Box, Button, Card, CardContent, CircularProgress, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { ErrorDialog } from '../../components/ErrorDialog';
import { SuccessDialog } from '../../components/SuccessDialog';
import { useCreateTicketViewModel } from './useCreateTicketViewModel';

export function CreateTicketPage() {
  const vm = useCreateTicketViewModel();

  return (
    <Box sx={{ maxWidth: 760 }}>
      <Typography component="h1" variant="h5" sx={{ mb: 3 }}>
        Crear ticket
      </Typography>

      <Card variant="outlined">
        <CardContent sx={{ p: { xs: 2.5, md: 4 } }}>
          <Box component="form" onSubmit={vm.submit} noValidate>
            <Stack spacing={3}>
              {vm.isAdmin && (
                <TextField
                  id="ticket-requester"
                  select
                  label="Solicitante"
                  value={vm.fields.requesterUserId}
                  onChange={(event) => vm.setField('requesterUserId', event.target.value)}
                  onBlur={() => vm.markTouched('requesterUserId')}
                  error={Boolean(vm.errors.requesterUserId)}
                  helperText={vm.errors.requesterUserId}
                  required
                >
                  {vm.requesters.map((requester) => (
                    <MenuItem key={requester.id} value={String(requester.id)}>
                      {requester.fullName} ({requester.area})
                    </MenuItem>
                  ))}
                </TextField>
              )}

              <TextField
                id="ticket-title"
                label="Título"
                value={vm.fields.title}
                onChange={(event) => vm.setField('title', event.target.value)}
                onBlur={() => vm.markTouched('title')}
                error={Boolean(vm.errors.title)}
                helperText={vm.errors.title}
                autoComplete="off"
                required
                slotProps={{ htmlInput: { maxLength: 150 } }}
              />

              <TextField
                id="ticket-description"
                label="Descripción"
                value={vm.fields.description}
                onChange={(event) => vm.setField('description', event.target.value)}
                onBlur={() => vm.markTouched('description')}
                error={Boolean(vm.errors.description)}
                helperText={vm.errors.description}
                multiline
                minRows={5}
                required
                slotProps={{ htmlInput: { maxLength: 4000 } }}
              />

              <Box>
                <Button
                  type="submit"
                  variant="contained"
                  size="large"
                  disabled={vm.submitting}
                  startIcon={vm.submitting ? <CircularProgress size={18} color="inherit" /> : undefined}
                >
                  {vm.submitting ? 'Creando...' : 'Crear ticket'}
                </Button>
              </Box>
            </Stack>
          </Box>
        </CardContent>
      </Card>

      <SuccessDialog
        open={vm.createdTicket !== null}
        title="Ticket creado"
        message={vm.createdTicket ? `El ticket quedó registrado con el número ${vm.createdTicket.ticketNumber}.` : ''}
        onClose={vm.dismissSuccess}
      />
      <ErrorDialog
        open={vm.errorMessage !== null}
        title="No se pudo crear el ticket"
        message={vm.errorMessage ?? ''}
        onClose={vm.dismissError}
      />
    </Box>
  );
}
