import { Box, CircularProgress } from '@mui/material';

export function FullScreenLoader() {
  return (
    <Box
      role="status"
      aria-label="Cargando"
      sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', bgcolor: 'background.default' }}
    >
      <CircularProgress />
    </Box>
  );
}
