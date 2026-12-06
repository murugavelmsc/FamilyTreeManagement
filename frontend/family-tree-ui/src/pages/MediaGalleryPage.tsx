import { Alert, Autocomplete, Box, Button, Card, CardContent, Chip, Divider, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type FamilyOption = { id: string; familyName: string };
type PersonOption = { id: string; firstName: string; middleName?: string; lastName: string; displayName?: string };
type MediaItem = {
  id: string;
  fileName: string;
  mediaType: number;
  filePath: string;
  thumbnailPath?: string;
  description?: string;
  albumName?: string;
  capturedDate?: string;
  locationName?: string;
  tags?: string;
};
const mediaTypes = [
  'Profile photo', 'Family photo', 'Wedding photo', 'Childhood photo',
  'Video', 'Audio', 'Document scan', 'Certificate', 'Other'
];
const personName = (person: PersonOption) => person.displayName || [person.firstName, person.middleName, person.lastName].filter(Boolean).join(' ');

export default function MediaGalleryPage() {
  const { t } = useLanguage();
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [family, setFamily] = useState<FamilyOption | null>(null);
  const [persons, setPersons] = useState<PersonOption[]>([]);
  const [person, setPerson] = useState<PersonOption | null>(null);
  const [mediaType, setMediaType] = useState(1);
  const [description, setDescription] = useState('');
  const [albumName, setAlbumName] = useState('');
  const [capturedDate, setCapturedDate] = useState('');
  const [locationName, setLocationName] = useState('');
  const [tags, setTags] = useState('');
  const [albumFilter, setAlbumFilter] = useState('all');
  const [search, setSearch] = useState('');
  const [file, setFile] = useState<File | null>(null);
  const [items, setItems] = useState<MediaItem[]>([]);
  const [message, setMessage] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [isUploading, setIsUploading] = useState(false);

  useEffect(() => {
    apiClient.get<FamilyOption[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } })
      .then((response) => setFamilies(response.data ?? []))
      .catch(() => setMessage(t("Unable to load families.")));
  }, []);

  useEffect(() => {
    setPersons([]);
    setPerson(null);
    setItems([]);
    if (!family) return;
    apiClient.get<PersonOption[]>(`/Persons/family/${family.id}`)
      .then((response) => setPersons(response.data ?? []))
      .catch(() => setMessage(t("Unable to load family members.")));
  }, [family?.id]);

  const loadMedia = async () => {
    if (!family) {
      setMessage(t("Choose a family before opening the gallery."));
      return;
    }
    setIsLoading(true);
    try {
      const response = await apiClient.get<MediaItem[]>(`/Media/family/${family.id}`, { params: { pageSize: 100 } });
      setItems(response.data ?? []);
      setMessage('');
    } catch {
      setMessage(t("Unable to load media."));
    } finally {
      setIsLoading(false);
    }
  };

  const uploadMedia = async () => {
    if (!family || !file) {
      setMessage(t("Choose a family and a file before uploading."));
      return;
    }
    const formData = new FormData();
    formData.append('familyId', family.id);
    if (person) formData.append('personId', person.id);
    formData.append('mediaType', String(mediaType));
    formData.append('description', description);
    if (albumName.trim()) formData.append('albumName', albumName.trim());
    if (capturedDate) formData.append('capturedDate', capturedDate);
    if (locationName.trim()) formData.append('locationName', locationName.trim());
    if (tags.trim()) formData.append('tags', tags.trim());
    formData.append('file', file);
    setIsUploading(true);
    setMessage('');
    try {
      await apiClient.post('/Media/upload', formData);
      setFile(null);
      setDescription('');
      setAlbumName('');
      setCapturedDate('');
      setLocationName('');
      setTags('');
      await loadMedia();
      setMessage(t("Media uploaded successfully."));
    } catch {
      setMessage(t("Unable to upload media."));
    } finally {
      setIsUploading(false);
    }
  };

  return (
    <PageCard title={t("Photos & Media")}>
      <Stack spacing={3}>
        <Typography variant="body2" color="text.secondary">
          Keep family photographs, recordings and important scanned documents together in one archive.
        </Typography>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' }, gap: 2 }}>
          <Autocomplete
            options={families}
            value={family}
            onChange={(_, value) => { setFamily(value); setMessage(''); }}
            getOptionLabel={(option) => option.familyName}
            isOptionEqualToValue={(option, value) => option.id === value.id}
            renderInput={(params) => <TextField {...params} label={t("Family")} placeholder={t("Search family names")} />}
          />
          <Autocomplete
            options={persons}
            value={person}
            onChange={(_, value) => setPerson(value)}
            getOptionLabel={personName}
            isOptionEqualToValue={(option, value) => option.id === value.id}
            disabled={!family}
            renderInput={(params) => <TextField {...params} label={t("Person (optional)")} placeholder={t("Attach to a family member")} />}
          />
        </Box>
        <Divider />
        <Typography variant="subtitle2" sx={{ fontWeight: 700 }}>{t("Add to the archive")}</Typography>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
          <TextField select label={t("Media type")} value={mediaType} onChange={(event) => setMediaType(Number(event.target.value))} fullWidth>
            {mediaTypes.map((type, index) => <MenuItem key={type} value={index + 1}>{t(type)}</MenuItem>)}
          </TextField>
          <Button variant="outlined" component="label" sx={{ minHeight: 42, justifyContent: 'flex-start', px: 1.5, overflow: 'hidden' }}>
            <Box sx={{ minWidth: 0, textOverflow: 'ellipsis', overflow: 'hidden', whiteSpace: 'nowrap' }}>{file?.name || 'Choose a file'}</Box>
            <input type="file" hidden accept="image/*,video/*,audio/*,.pdf" onChange={(event) => setFile(event.target.files?.[0] || null)} />
          </Button>
        </Box>
        <TextField label={t("Album name")} value={albumName} onChange={(event) => setAlbumName(event.target.value)} fullWidth placeholder={t("e.g. 2024 Family Reunion")} />
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
          <TextField label={t("Date captured")} type="date" value={capturedDate} onChange={(event) => setCapturedDate(event.target.value)} InputLabelProps={{ shrink: true }} fullWidth />
          <TextField label={t("Location")} value={locationName} onChange={(event) => setLocationName(event.target.value)} fullWidth />
        </Box>
        <TextField label={t("People or tags (comma separated)")} value={tags} onChange={(event) => setTags(event.target.value)} fullWidth placeholder={t("e.g. grandparents, reunion, childhood")} />
        <TextField label={t("Caption or description (optional)")} value={description} onChange={(event) => setDescription(event.target.value)} fullWidth multiline minRows={2} />
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.25}>
          <Button variant="contained" onClick={() => void uploadMedia()} disabled={!family || !file || isUploading}>
            {isUploading ? 'Uploading…' : 'Upload media'}
          </Button>
          <Button variant="outlined" onClick={() => void loadMedia()} disabled={!family || isLoading}>
            {isLoading ? 'Loading…' : 'Refresh gallery'}
          </Button>
        </Stack>
        {message && <Alert severity={message.startsWith('Unable') ? 'error' : 'success'}>{message}</Alert>}
        <Divider />
        <Stack direction="row" justifyContent="space-between" alignItems="center">
          <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>{t("Family gallery")}</Typography>
          <Chip size="small" label={items.length} />
        </Stack>
        {items.length > 0 && (
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField label={t("Search memories")} value={search} onChange={(event) => setSearch(event.target.value)} fullWidth />
            <TextField select label={t("Album")} value={albumFilter} onChange={(event) => setAlbumFilter(event.target.value)} sx={{ minWidth: 220 }}>
              <MenuItem value="all">{t("All albums")}</MenuItem>
              {Array.from(new Set(items.map((item) => item.albumName).filter(Boolean))).sort().map((name) => <MenuItem key={name} value={name}>{name}</MenuItem>)}
            </TextField>
          </Stack>
        )}
        {items.length ? (
          <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr 1fr', sm: 'repeat(3, 1fr)', lg: 'repeat(4, 1fr)' }, gap: 1.5 }}>
            {items.filter((item) => (albumFilter === 'all' || item.albumName === albumFilter) && [item.fileName, item.albumName, item.description, item.locationName, item.tags].filter(Boolean).join(' ').toLocaleLowerCase().includes(search.trim().toLocaleLowerCase())).map((item) => (
              <Card key={item.id} variant="outlined" sx={{ borderRadius: 2, minWidth: 0 }}>
                {item.thumbnailPath ? (
                  <Box component="img" src={item.thumbnailPath} alt={item.fileName} sx={{ display: 'block', width: '100%', aspectRatio: '4 / 3', objectFit: 'cover', bgcolor: '#f2f5f1' }} />
                ) : (
                  <Box sx={{ display: 'grid', placeItems: 'center', aspectRatio: '4 / 3', bgcolor: '#f4f7f3' }}>
                    <Typography variant="caption" color="text.secondary">{mediaTypes[item.mediaType - 1] || 'Family file'}</Typography>
                  </Box>
                )}
                <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
                  <Typography variant="body2" noWrap sx={{ fontWeight: 700 }} title={item.fileName}>{item.fileName}</Typography>
                  {item.albumName && <Chip size="small" label={item.albumName} sx={{ mt: 0.5, maxWidth: '100%' }} />}
                  {item.description && <Typography variant="caption" color="text.secondary" display="block" sx={{ mt: 0.5 }}>{item.description}</Typography>}
                  {item.capturedDate && <Typography variant="caption" color="text.secondary" display="block">{new Date(item.capturedDate).toLocaleDateString()}</Typography>}
                  {item.locationName && <Typography variant="caption" color="text.secondary" display="block">{item.locationName}</Typography>}
                  {item.tags && <Typography variant="caption" color="text.secondary" display="block">{item.tags}</Typography>}
                  <Button component="a" href={item.filePath} target="_blank" rel="noreferrer" size="small" sx={{ mt: 0.75, px: 0 }}>{t("Open file")}</Button>
                </CardContent>
              </Card>
            ))}
          </Box>
        ) : (
          <Box sx={{ py: 3, textAlign: 'center', border: '1px dashed', borderColor: 'divider', borderRadius: 2 }}>
            <Typography variant="body2" color="text.secondary">{family ? 'No media has been added to this family yet.' : 'Choose a family to browse its archive.'}</Typography>
          </Box>
        )}
      </Stack>
    </PageCard>
  );
}
