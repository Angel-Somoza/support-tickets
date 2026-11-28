import { Box } from '@mui/material';

export function LoginArtwork() {
  return (
    <Box
      component="svg"
      viewBox="0 0 600 800"
      preserveAspectRatio="xMidYMid slice"
      aria-hidden="true"
      focusable="false"
      sx={{ position: 'absolute', inset: 0, width: '100%', height: '100%' }}
    >
      <defs>
        <linearGradient id="artwork-bg" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0" stopColor="#062646" />
          <stop offset="1" stopColor="#0E4A86" />
        </linearGradient>
        <pattern id="artwork-dots" width="18" height="18" patternUnits="userSpaceOnUse">
          <circle cx="2" cy="2" r="1.6" fill="#FFFFFF" fillOpacity="0.28" />
        </pattern>
        <mask id="ticket-mask">
          <rect x="0" y="0" width="600" height="800" fill="#000" />
          <rect x="110" y="0" width="380" height="140" rx="18" fill="#FFF" />
          <circle cx="110" cy="70" r="15" fill="#000" />
          <circle cx="490" cy="70" r="15" fill="#000" />
        </mask>
      </defs>

      <rect width="600" height="800" fill="url(#artwork-bg)" />

      <circle cx="540" cy="110" r="190" fill="#1AA3B8" fillOpacity="0.16" />
      <circle cx="40" cy="720" r="230" fill="#3F72AB" fillOpacity="0.28" />
      <circle cx="44" cy="520" r="84" fill="none" stroke="#F5B83D" strokeOpacity="0.85" strokeWidth="3" />
      <rect x="44" y="64" width="144" height="108" fill="url(#artwork-dots)" />

      <g transform="translate(0 120) rotate(-7 300 300)">
        <g transform="translate(0 70)" mask="url(#ticket-mask)">
          <rect x="110" y="0" width="380" height="140" rx="18" fill="#1D5BA0" />
        </g>
      </g>

      <g transform="translate(0 255) rotate(3 300 300)">
        <g mask="url(#ticket-mask)">
          <rect x="110" y="0" width="380" height="140" rx="18" fill="#FFFFFF" />
        </g>
        <rect x="146" y="30" width="170" height="13" rx="6.5" fill="#0B3C70" />
        <rect x="146" y="58" width="250" height="10" rx="5" fill="#CBD5E3" />
        <rect x="146" y="80" width="200" height="10" rx="5" fill="#CBD5E3" />
        <rect x="146" y="106" width="86" height="20" rx="10" fill="#F5B83D" />
        <circle cx="440" cy="40" r="18" fill="#1AA3B8" />
        <path d="M431 40.5 L437.5 47 L449 34" fill="none" stroke="#FFFFFF" strokeWidth="4" strokeLinecap="round" strokeLinejoin="round" />
      </g>

      <g transform="translate(0 410) rotate(-3 300 300)">
        <g mask="url(#ticket-mask)">
          <rect x="110" y="0" width="380" height="140" rx="18" fill="#EAF1FA" />
        </g>
        <circle cx="160" cy="48" r="18" fill="#0B3C70" />
        <rect x="190" y="34" width="150" height="12" rx="6" fill="#0B3C70" />
        <rect x="190" y="56" width="110" height="9" rx="4.5" fill="#9FB3CC" />
        <rect x="146" y="90" width="300" height="9" rx="4.5" fill="#C3D1E3" />
        <rect x="146" y="110" width="220" height="9" rx="4.5" fill="#C3D1E3" />
      </g>
    </Box>
  );
}
