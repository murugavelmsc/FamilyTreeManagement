import { Card, CardContent, Typography } from '@mui/material';
import { PropsWithChildren } from 'react';

type Props = PropsWithChildren<{ title: string }>;

export default function PageCard({ title, children }: Props) {
  return (
    <Card sx={{
      border: '1px solid rgba(4,93,86,0.16)',
      boxShadow: '0 10px 30px rgba(4,93,86,0.08)',
      background: 'rgba(255,253,247,0.96)'
    }}>
      <CardContent sx={{ p: { xs: 2, sm: 3 }, '&:last-child': { pb: { xs: 2, sm: 3 } } }}>
        <Typography variant="h5" sx={{ mb: 3, pb: 1.5, borderBottom: '1px solid', borderColor: 'divider' }}>{title}</Typography>
        {children}
      </CardContent>
    </Card>
  );
}
