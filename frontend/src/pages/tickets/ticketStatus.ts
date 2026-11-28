export const CLOSED_STATUS_ID = 4;

export const STATUS_OPTIONS = [
  { id: '1', label: 'Abierto' },
  { id: '2', label: 'En Proceso' },
  { id: '3', label: 'Resuelto' },
  { id: '4', label: 'Cerrado' }
];

export function statusColor(statusId: number): 'info' | 'warning' | 'success' | 'default' {
  if (statusId === 1) {
    return 'info';
  }
  if (statusId === 2) {
    return 'warning';
  }
  if (statusId === 3) {
    return 'success';
  }
  return 'default';
}
