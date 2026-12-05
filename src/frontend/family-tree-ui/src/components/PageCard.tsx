import { Card, CardContent, Divider, Typography } from '@mui/material';
import type { PropsWithChildren } from 'react';

type Props = PropsWithChildren<{ title: string; className?: string }>;

export default function PageCard({ title, children, className }: Props) {
  return (
    <Card className={['page-card', className].filter(Boolean).join(' ')}>
      <CardContent className="page-card-content">
        <Typography className="page-kicker">FAMILY ARCHIVE</Typography>
        <Typography variant="h4" component="h1" className="page-title">{title}</Typography>
        <Divider className="page-title-divider" />
        {children}
      </CardContent>
    </Card>
  );
}
