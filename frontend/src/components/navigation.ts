import AddCircleOutlineOutlined from '@mui/icons-material/AddCircleOutlineOutlined';
import ConfirmationNumberOutlined from '@mui/icons-material/ConfirmationNumberOutlined';
import GroupOutlined from '@mui/icons-material/GroupOutlined';
import HomeOutlined from '@mui/icons-material/HomeOutlined';
import PersonAddAltOutlined from '@mui/icons-material/PersonAddAltOutlined';
import type { SvgIconComponent } from '@mui/icons-material';
import { ROLE_HOME } from '../auth/roles';
import type { UserRole } from '../types/auth';

export interface NavItem {
  label: string;
  path: string;
  icon: SvgIconComponent;
}

export const NAVIGATION: Record<UserRole, NavItem[]> = {
  Administrator: [
    { label: 'Inicio', path: ROLE_HOME.Administrator, icon: HomeOutlined },
    { label: 'Tickets', path: '/admin/tickets', icon: ConfirmationNumberOutlined },
    { label: 'Crear ticket', path: '/admin/tickets/nuevo', icon: AddCircleOutlineOutlined },
    { label: 'Usuarios', path: '/admin/usuarios', icon: GroupOutlined },
    { label: 'Registrar usuario', path: '/admin/usuarios/nuevo', icon: PersonAddAltOutlined }
  ],
  Technician: [
    { label: 'Inicio', path: ROLE_HOME.Technician, icon: HomeOutlined },
    { label: 'Mis tickets', path: '/tecnico/tickets', icon: ConfirmationNumberOutlined }
  ],
  Requester: [
    { label: 'Inicio', path: ROLE_HOME.Requester, icon: HomeOutlined },
    { label: 'Mis tickets', path: '/solicitante/tickets', icon: ConfirmationNumberOutlined },
    { label: 'Crear ticket', path: '/solicitante/tickets/nuevo', icon: AddCircleOutlineOutlined }
  ]
};
