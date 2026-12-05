import { Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import PageCard from '../components/PageCard';
import { apiClient } from '../services/apiClient';

type MediaItem = {
  id: string;
  fileName: string;
  mediaType: number;
  filePath: string;
  thumbnailPath?: string;
  description?: string;
};

const mediaTypes = [
  'Profile photo', 'Family photo', 'Wedding photo', 'Childhood photo',
  'Video', 'Audio', 'Document scan', 'Certificate', 'Other'
];

export default function MediaGalleryPage() {
  const [familyId, setFamilyId] = useState('');
  const [personId, setPersonId] = useState('');
  const [mediaType, setMediaType] = useState(1);
  const [description, setDescription] = useState('');
  const [file, setFile] = useState<File | null>(null);
  const [items, setItems] = useState<MediaItem[]>([]);
  const [message, setMessage] = useState('');

  const loadMedia = async () => {
    if (!familyId) return;
    try {
      const response = await apiClient.get<MediaItem[]>(`/Media/family/${familyId}`, { params: { pageSize: 100 } });
      setItems(response.data);
      setMessage('');
    } catch {
      setMessage('Unable to load media.');
    }
  };

  const uploadMedia = async () => {
    if (!familyId || !file) {
      setMessage('Select a family and file first.');
      return;
    }

    const formData = new FormData();
    formData.append('familyId', familyId);
    if (personId) formData.append('personId', personId);
    formData.append('mediaType', String(mediaType));
    formData.append('description', description);
    formData.append('file', file);

    try {
      await apiClient.post('/Media/upload', formData);
      setMessage('Media uploaded successfully.');
      setFile(null);
      await loadMedia();
    } catch {
      setMessage('Unable to upload media.');
    }
  };

  return (
    <PageCard title="Media Gallery">
      <Stack spacing={2}>
        <TextField label="Family ID" value={familyId} onChange={(event) => setFamilyId(event.target.value)} fullWidth />
        <TextField label="Person ID (optional)" value={personId} onChange={(event) => setPersonId(event.target.value)} fullWidth />
        <TextField select label="Media type" value={mediaType} onChange={(event) => setMediaType(Number(event.target.value))} fullWidth>
          {mediaTypes.map((type, index) => <MenuItem key={type} value={index + 1}>{type}</MenuItem>)}
        </TextField>
        <TextField label="Description" value={description} onChange={(event) => setDescription(event.target.value)} fullWidth />
        <Button variant="outlined" component="label">
          {file?.name || 'Choose media file'}
          <input type="file" hidden onChange={(event) => setFile(event.target.files?.[0] || null)} />
        </Button>
        <Stack direction="row" spacing={1}>
          <Button variant="contained" onClick={uploadMedia}>Upload Media</Button>
          <Button variant="outlined" onClick={loadMedia}>Load Gallery</Button>
        </Stack>
        {items.map((item) => (
          <Stack key={item.id} direction="row" spacing={2} alignItems="center" sx={{ borderBottom: '1px solid', borderColor: 'divider', py: 1 }}>
            {item.thumbnailPath && <img src={item.thumbnailPath} alt={item.fileName} width="64" height="64" style={{ objectFit: 'cover' }} />}
            <Typography>{item.fileName}</Typography>
            <Button component="a" href={item.filePath} target="_blank" rel="noreferrer">Open</Button>
          </Stack>
        ))}
        {message && <Typography color={message.startsWith('Unable') ? 'error' : 'success'}>{message}</Typography>}
      </Stack>
    </PageCard>
  );
}
