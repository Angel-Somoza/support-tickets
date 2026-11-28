import HomeOutlined from '@mui/icons-material/HomeOutlined';
import type { SvgIconComponent } from '@mui/icons-material';
import { ROLE_HOME } from '../auth/roles';
import type { UserRole } from '../types/auth';

export interface NavItem {
  label: string;
  path: string;
  icon: SvgIconComponent;
}

export const NAVIGATION: Record<UserRole, NavItem[]> = {
  Administrator: [{ label: 'Inicio', path: ROLE_HOME.Administrator, icon: HomeOutlined }],
  Technician: [{ label: 'Inicio', path: ROLE_HOME.Technician, icon: HomeOutlined }],
  Requester: [{ label: 'Inicio', path: ROLE_HOME.Requester, icon: HomeOutlined }]
};
