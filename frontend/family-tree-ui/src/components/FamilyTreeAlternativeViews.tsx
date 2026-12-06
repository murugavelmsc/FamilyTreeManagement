import { Avatar, Box, Paper, Stack, Typography } from '@mui/material';
import type { Node } from '@xyflow/react';
import { useLanguage } from '../i18n';

export type FamilyTreeDisplayMode = 'horizontal' | 'wide' | 'radial' | 'generations' | 'list';

type PersonNodeData = {
  label?: string;
  attributes?: { personId?: string; gender?: string; dateOfBirth?: string; currentLocation?: string };
  role?: string;
  roleLabel?: string;
  depth?: number;
  selected?: boolean;
  personId?: string;
};

type Props = {
  mode: Exclude<FamilyTreeDisplayMode, 'horizontal' | 'wide'>;
  nodes: Node[];
  selectedPersonId?: string;
  onSelect: (personId: string) => void;
};

const nameFromNode = (node: Node) => {
  const data = node.data as PersonNodeData;
  return (data.label ?? 'Unnamed person').replace(/^(Father|Mother|Parent|Daughter|Son|Child|Spouse|Self)\s*:\s*/, '').trim();
};

const initials = (name: string) => name.split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]?.toUpperCase()).join('') || 'NA';

const PersonCard = ({ node, selected, onSelect }: { node: Node; selected: boolean; onSelect: () => void }) => {
  const { t } = useLanguage();
  const data = node.data as PersonNodeData;
  const name = nameFromNode(node);
  const role = data.roleLabel || (data.role === 'root' ? 'Selected person' : data.role === 'spouse' ? 'Spouse' : data.role === 'ancestor' ? 'Ancestor' : 'Family member');
  const year = data.attributes?.dateOfBirth ? new Date(data.attributes.dateOfBirth).getFullYear() : null;
  return (
    <Paper
      component="button"
      type="button"
      onClick={onSelect}
      elevation={0}
      sx={{
        display: 'flex', alignItems: 'center', gap: 1.2, width: '100%', minWidth: 0, p: 1.35,
        textAlign: 'left', cursor: 'pointer', border: '1px solid',
        borderColor: selected ? '#3976c6' : '#e4e9e4', borderRadius: 2.5,
        bgcolor: selected ? '#edf4ff' : '#fff',
        boxShadow: selected ? '0 0 0 2px rgba(57,118,198,.12)' : '0 3px 12px rgba(30,55,40,.035)',
        '&:hover': { borderColor: '#9bb9a3', bgcolor: selected ? '#edf4ff' : '#f8fbf8' }
      }}
    >
      <Avatar sx={{ width: 40, height: 40, fontSize: '.75rem', fontWeight: 800, bgcolor: selected ? '#3976c6' : data.role === 'spouse' ? '#c49a3a' : data.role === 'ancestor' ? '#4b8a78' : '#8b9b91' }}>
        {initials(name)}
      </Avatar>
      <Box sx={{ minWidth: 0, flex: 1 }}>
        <Typography variant="caption" sx={{ display: 'block', color: '#718078', fontWeight: 800, textTransform: 'uppercase', letterSpacing: '.06em' }}>{t(role)}</Typography>
        <Typography variant="body2" noWrap sx={{ color: '#263b30', fontWeight: 750 }}>{name}</Typography>
        {year && <Typography variant="caption" color="text.secondary">{year}</Typography>}
      </Box>
      {selected && <Typography variant="caption" sx={{ color: '#3976c6', fontWeight: 800 }}>{t('Selected')}</Typography>}
    </Paper>
  );
};

export default function FamilyTreeAlternativeViews({ mode, nodes, selectedPersonId, onSelect }: Props) {
  const { t } = useLanguage();
  const selectedNode = nodes.find((node) => node.id === selectedPersonId) ?? nodes[0];
  const others = nodes.filter((node) => node.id !== selectedNode?.id);

  if (mode === 'list') {
    return (
      <Stack spacing={1.1} sx={{ p: { xs: 1, md: 2 }, maxHeight: 620, overflow: 'auto', bgcolor: '#f8faf8', borderRadius: 2 }}>
        <Typography variant="subtitle2" sx={{ color: '#627269', mb: 0.5 }}>{nodes.length} {t('family members · select a person to open their profile')}</Typography>
        {nodes.map((node) => (
          <PersonCard key={node.id} node={node} selected={node.id === selectedPersonId} onSelect={() => onSelect(node.id)} />
        ))}
      </Stack>
    );
  }

  if (mode === 'generations') {
    const groups = [...new Set(nodes.map((node) => Number((node.data as PersonNodeData).depth ?? 0)))].sort((a, b) => a - b);
    return (
      <Box sx={{ display: 'flex', gap: 2, p: 2, overflowX: 'auto', minHeight: 460, bgcolor: '#f8faf8', borderRadius: 2 }}>
        {groups.map((depth) => {
          const generationNodes = nodes.filter((node) => Number((node.data as PersonNodeData).depth ?? 0) === depth);
          return (
            <Box key={depth} sx={{ flex: '0 0 245px', display: 'flex', flexDirection: 'column', gap: 1.2 }}>
              <Box sx={{ pb: 1, borderBottom: '1px solid #dfe7df' }}>
                <Typography variant="overline" sx={{ color: '#829087', fontWeight: 800 }}>{t('Generation')} {depth + 1}</Typography>
                <Typography variant="caption" color="text.secondary">{generationNodes.length} {t(generationNodes.length === 1 ? 'person' : 'people')}</Typography>
              </Box>
              {generationNodes.map((node) => (
                <PersonCard key={node.id} node={node} selected={node.id === selectedPersonId} onSelect={() => onSelect(node.id)} />
              ))}
            </Box>
          );
        })}
      </Box>
    );
  }

  const radius = others.length > 12 ? 275 : 225;
  return (
    <Box sx={{ position: 'relative', minHeight: 590, overflow: 'hidden', borderRadius: 2, bgcolor: '#f8faf8', display: 'grid', placeItems: 'center' }}>
      <Box sx={{ position: 'absolute', width: radius * 2, height: radius * 2, maxWidth: '85%', maxHeight: '85%', border: '1px dashed #cbd8ce', borderRadius: '50%' }} />
      <Box sx={{ position: 'absolute', width: radius * 1.35, height: radius * 1.35, border: '1px solid #e3ebe4', borderRadius: '50%' }} />
      {others.map((node, index) => {
        const angle = (360 / Math.max(others.length, 1)) * index - 90;
        const style = {
          position: 'absolute' as const,
          left: '50%',
          top: '50%',
          width: 205,
          transform: `translate(-50%, -50%) rotate(${angle}deg) translateY(-${radius}px) rotate(-${angle}deg)`
        };
        return (
          <Box key={node.id} sx={style}>
            <PersonCard node={node} selected={node.id === selectedPersonId} onSelect={() => onSelect(node.id)} />
          </Box>
        );
      })}
      {selectedNode && (
        <Box sx={{ zIndex: 1, width: 230 }}>
          <PersonCard node={selectedNode} selected={selectedNode.id === selectedPersonId} onSelect={() => onSelect(selectedNode.id)} />
        </Box>
      )}
      {nodes.length === 0 && <Typography color="text.secondary">{t('No family members to display.')}</Typography>}
    </Box>
  );
}
