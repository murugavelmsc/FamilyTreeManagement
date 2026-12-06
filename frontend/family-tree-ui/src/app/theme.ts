import { createTheme } from '@mui/material';

export const createAppTheme = (mode: 'light' | 'dark') => createTheme({
  palette: {
    ...(mode === 'dark' ? {
    mode: 'dark',
    primary: { main: '#8fc5a1', dark: '#6ca982', light: '#c0e2ca' },
    secondary: { main: '#d5a889', dark: '#b98768', light: '#ead0bf' },
    background: { default: '#111a15', paper: '#1b2820' },
    text: { primary: '#edf4ee', secondary: '#b1c0b5' },
    divider: '#34453a'
  } : {
    mode: 'light',
    primary: { main: '#245b46', dark: '#194533', light: '#e4eee7' },
    secondary: { main: '#a66f4f', dark: '#805239', light: '#f3e8df' },
    background: { default: '#f4f6f2', paper: '#ffffff' },
    text: { primary: '#1d2b24', secondary: '#65736b' },
    divider: '#e7ece7'
    }),
    success: { main: '#38815f' },
    warning: { main: '#ad773c' },
    error: { main: '#b94b4b' },
    info: { main: '#47789a' }
  },
  typography: {
    fontFamily: '"DM Sans", "Noto Sans Tamil", "Noto Sans Devanagari", sans-serif',
    h1: { fontFamily: '"DM Serif Display", Georgia, serif', fontWeight: 400, letterSpacing: '-0.035em' },
    h2: { fontFamily: '"DM Serif Display", Georgia, serif', fontWeight: 400, letterSpacing: '-0.025em' },
    h3: { fontFamily: '"DM Serif Display", Georgia, serif', fontWeight: 400, letterSpacing: '-0.02em' },
    h4: { fontFamily: '"DM Serif Display", Georgia, serif', fontWeight: 400, letterSpacing: '-0.015em' },
    h5: { fontFamily: '"DM Sans", sans-serif', fontWeight: 700, letterSpacing: '-0.02em' },
    h6: { fontFamily: '"DM Sans", sans-serif', fontWeight: 700 },
    button: { fontWeight: 600, letterSpacing: 0 },
    body1: { lineHeight: 1.6 },
    body2: { lineHeight: 1.55 }
  },
  shape: { borderRadius: 12 },
  components: {
    MuiPaper: {
      styleOverrides: {
        root: { backgroundImage: 'none' }
      }
    },
    MuiCard: {
      styleOverrides: {
        root: {
          overflow: 'hidden',
          border: '1px solid #e7ece7',
          boxShadow: '0 2px 8px rgba(27, 47, 36, 0.035)'
        }
      }
    },
    MuiButton: {
      defaultProps: { disableElevation: true },
      styleOverrides: {
        root: {
          minHeight: 38,
          textTransform: 'none',
          borderRadius: 10,
          fontWeight: 600,
          transition: 'background-color 140ms ease, border-color 140ms ease, box-shadow 140ms ease, transform 140ms ease'
        },
        contained: {
          boxShadow: '0 2px 5px rgba(36, 91, 70, 0.12)',
          '&:hover': { boxShadow: '0 4px 12px rgba(36, 91, 70, 0.16)' }
        },
        outlined: {
          borderColor: '#d8e2d9',
          '&:hover': { borderColor: '#9bb5a1', backgroundColor: '#f6f9f6' }
        },
        sizeSmall: { minHeight: 32, borderRadius: 8 }
      }
    },
    MuiIconButton: {
      styleOverrides: {
        root: {
          borderRadius: 10,
          '&:hover': { backgroundColor: '#edf3ee' }
        }
      }
    },
    MuiOutlinedInput: {
      styleOverrides: {
        root: {
          minHeight: 42,
          borderRadius: 10,
          backgroundColor: '#fff',
          transition: 'box-shadow 140ms ease, border-color 140ms ease',
          '&:hover .MuiOutlinedInput-notchedOutline': { borderColor: '#a9bbae' },
          '&.Mui-focused': { boxShadow: '0 0 0 3px rgba(36, 91, 70, 0.09)' }
        },
        notchedOutline: { borderColor: '#dfe6df' },
        input: { fontSize: '0.875rem' }
      }
    },
    MuiInputLabel: {
      styleOverrides: {
        root: { color: '#68776d', fontSize: '0.875rem' }
      }
    },
    MuiFormHelperText: {
      styleOverrides: {
        root: { marginLeft: 2, fontSize: '0.72rem' }
      }
    },
    MuiTextField: {
      defaultProps: { size: 'small', variant: 'outlined' }
    },
    MuiSelect: {
      styleOverrides: {
        select: { minHeight: '1.25em', display: 'flex', alignItems: 'center' }
      }
    },
    MuiAutocomplete: {
      styleOverrides: {
        paper: { border: '1px solid #e7ece7', boxShadow: '0 12px 32px rgba(27, 47, 36, 0.12)' },
        option: { minHeight: 40, fontSize: '0.875rem' },
        tag: { borderRadius: 7 }
      }
    },
    MuiTableContainer: {
      styleOverrides: {
        root: {
          borderRadius: 12,
          border: '1px solid #e7ece7',
          boxShadow: 'none',
          overflowX: 'auto'
        }
      }
    },
    MuiTable: {
      styleOverrides: {
        root: { borderCollapse: 'separate', borderSpacing: 0 }
      }
    },
    MuiTableCell: {
      styleOverrides: {
        root: { padding: '12px 16px', borderBottom: '1px solid #edf1ed', fontSize: '0.84rem' },
        head: {
          color: '#5e6e63',
          backgroundColor: '#f7f9f6',
          fontSize: '0.7rem',
          fontWeight: 700,
          letterSpacing: '0.055em',
          textTransform: 'uppercase',
          whiteSpace: 'nowrap'
        }
      }
    },
    MuiTableRow: {
      styleOverrides: {
        root: {
          '&:last-child td': { borderBottom: 0 },
          '&:hover td': { backgroundColor: '#fafcf9' }
        }
      }
    },
    MuiTabs: {
      styleOverrides: {
        root: { minHeight: 42 },
        indicator: { height: 3, borderRadius: '3px 3px 0 0' }
      }
    },
    MuiTab: {
      styleOverrides: {
        root: {
          minHeight: 42,
          padding: '9px 15px',
          textTransform: 'none',
          fontSize: '0.84rem',
          fontWeight: 600
        }
      }
    },
    MuiChip: {
      styleOverrides: {
        root: { borderRadius: 8, fontWeight: 600 },
        sizeSmall: { height: 25, fontSize: '0.72rem' }
      }
    },
    MuiAlert: {
      styleOverrides: {
        root: { borderRadius: 11, alignItems: 'center' },
        message: { fontSize: '0.84rem', lineHeight: 1.5 }
      }
    },
    MuiDialog: {
      styleOverrides: {
        paper: { border: '1px solid #e7ece7', borderRadius: 18, boxShadow: '0 22px 60px rgba(27, 47, 36, 0.18)' }
      }
    },
    MuiDialogTitle: {
      styleOverrides: {
        root: { padding: '22px 24px 12px', fontWeight: 700, letterSpacing: '-0.02em' }
      }
    },
    MuiDialogContent: {
      styleOverrides: {
        root: { padding: '12px 24px 20px' }
      }
    },
    MuiDialogActions: {
      styleOverrides: {
        root: { padding: '12px 24px 22px', gap: 8 }
      }
    },
    MuiTooltip: {
      styleOverrides: {
        tooltip: { borderRadius: 8, padding: '7px 10px', fontSize: '0.72rem' }
      }
    },
    MuiSwitch: {
      styleOverrides: {
        switchBase: { '&.Mui-checked': { color: '#245b46' }, '&.Mui-checked + .MuiSwitch-track': { backgroundColor: '#245b46', opacity: 0.45 } }
      }
    },
    MuiAccordion: {
      styleOverrides: {
        root: {
          border: '1px solid #e7ece7',
          borderRadius: '12px !important',
          boxShadow: 'none',
          '&::before': { display: 'none' },
          '& + &': { marginTop: 10 }
        }
      }
    }
  }
});
