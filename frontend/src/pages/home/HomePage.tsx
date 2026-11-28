import { Card, CardContent, Typography } from '@mui/material';
import { useAuth } from '../../auth/useAuth';
import { ROLE_LABELS } from '../../auth/roles';
import type { UserRole } from '../../types/auth';

const DESCRIPTIONS: Record<UserRole, string> = {
  Administrator: 'Desde aquí gestionará los usuarios, los tickets, las asignaciones y el historial de atención.',
  Technician: 'Desde aquí atenderá los tickets que se le asignen y consultará su historial.',
  Requester: 'Desde aquí podrá crear sus tickets de soporte y ver cómo avanzan.'
};

export function HomePage() {
  const { user } = useAuth();

  if (!user) {
    return null;
  }

  return (
    <Card variant="outlined" sx={{ maxWidth: 720 }}>
      <CardContent sx={{ p: 4 }}>
        <Typography variant="overline" color="text.secondary">
          {ROLE_LABELS[user.role]}
        </Typography>
        <Typography component="h1" variant="h5" gutterBottom>
          Bienvenido, {user.name}
        </Typography>
        <Typography color="text.secondary">{DESCRIPTIONS[user.role]}</Typography>
      </CardContent>
    </Card>
  );
}
