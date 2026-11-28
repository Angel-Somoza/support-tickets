import { Box } from '@mui/material';
import logo from '../assets/logo.png';

interface BrandLogoProps {
  size?: number;
}

export function BrandLogo({ size = 40 }: BrandLogoProps) {
  return (
    <Box
      component="img"
      src={logo}
      alt="Logo de la empresa"
      sx={{ width: size, height: size, display: 'block', flexShrink: 0 }}
    />
  );
}
