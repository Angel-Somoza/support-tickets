import { createTheme } from '@mui/material/styles';

export const theme = createTheme({
  palette: {
    primary: { main: '#0B3C70', dark: '#062646', light: '#3F72AB', contrastText: '#FFFFFF' },
    secondary: { main: '#1AA3B8' },
    background: { default: '#F4F6FA', paper: '#FFFFFF' },
    text: { primary: '#101828', secondary: '#667085' },
    divider: '#E4E7EC'
  },
  shape: { borderRadius: 10 },
  typography: {
    fontFamily: '"Inter", "Segoe UI", Roboto, Arial, sans-serif',
    h4: { fontWeight: 700 },
    h5: { fontWeight: 700 },
    h6: { fontWeight: 600 },
    button: { textTransform: 'none', fontWeight: 600 }
  },
  components: {
    MuiButton: {
      defaultProps: { disableElevation: true },
      styleOverrides: { root: { borderRadius: 10 } }
    },
    MuiTextField: {
      defaultProps: { fullWidth: true }
    },
    MuiDialog: {
      styleOverrides: { paper: { borderRadius: 16 } }
    }
  }
});
