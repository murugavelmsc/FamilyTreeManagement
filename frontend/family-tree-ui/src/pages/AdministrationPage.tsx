import { Box, Button, Chip, MenuItem, Stack, Switch, Tab, Tabs, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient, getApiErrorMessage } from '../services/apiClient';

type User = { id: string; email: string; firstName: string; lastName: string; isActive: boolean; roles: string[] };
type Role = { id: string; name: string; description?: string };
type RelationshipType = { relationshipTypeId: number; name: string; description?: string; isDirectional: boolean };

export default function AdministrationPage() {
  const { t } = useLanguage();
  const [tab, setTab] = useState(0);
  const [users, setUsers] = useState<User[]>([]);
  const [roles, setRoles] = useState<Role[]>([]);
  const [relationshipTypes, setRelationshipTypes] = useState<RelationshipType[]>([]);
  const [eventTypes, setEventTypes] = useState<Array<{ id: number; name: string }>>([]);
  const [permissions, setPermissions] = useState<string[]>([]);
  const [newRelationshipType, setNewRelationshipType] = useState('');
  const [message, setMessage] = useState('');
  const [compactMode, setCompactMode] = useState(localStorage.getItem('family-tree-compact') === 'true');
  const [themePreference, setThemePreference] = useState(() => localStorage.getItem('family-tree-theme') || 'system');

  const load = async () => {
    try {
      const [usersResponse, rolesResponse, relationshipsResponse, eventsResponse, permissionsResponse] = await Promise.all([
        apiClient.get<User[]>('/Administration/users'),
        apiClient.get<Role[]>('/Administration/roles'),
        apiClient.get<RelationshipType[]>('/Administration/relationship-types'),
        apiClient.get<Array<{ id: number; name: string }>>('/Administration/event-types'),
        apiClient.get<string[]>('/Administration/permissions')
      ]);
      setUsers(usersResponse.data);
      setRoles(rolesResponse.data);
      setRelationshipTypes(relationshipsResponse.data);
      setEventTypes(eventsResponse.data);
      setPermissions(permissionsResponse.data);
      setMessage('');
    } catch (error) {
      setMessage(getApiErrorMessage(error));
    }
  };

  useEffect(() => { void load(); }, []);

  const setActive = async (user: User) => {
    await apiClient.patch(`/Administration/users/${user.id}/active`, !user.isActive);
    await load();
  };

  const addRole = async (userId: string, roleId: string) => {
    await apiClient.post(`/Administration/users/${userId}/roles/${roleId}`);
    await load();
  };

  const removeRole = async (userId: string, roleId: string) => {
    await apiClient.delete(`/Administration/users/${userId}/roles/${roleId}`);
    await load();
  };

  const createRelationshipType = async () => {
    if (!newRelationshipType.trim()) return;
    await apiClient.post('/Administration/relationship-types', { name: newRelationshipType, isDirectional: true });
    setNewRelationshipType('');
    await load();
  };

  return (
    <PageCard title={t("Administration")}>
      <Tabs value={tab} onChange={(_, value) => setTab(value)} variant="scrollable" scrollButtons="auto" sx={{ mb: 3 }}>
        <Tab label={t("Users")} />
        <Tab label={t("Roles")} />
        <Tab label={t("Permissions")} />
        <Tab label={t("Relationship Types")} />
        <Tab label={t("Event Types")} />
        <Tab label={t("Settings")} />
      </Tabs>
      {message && <Typography color="error" sx={{ mb: 2 }}>{message}</Typography>}

      {tab === 0 && (
        <Stack spacing={2}>
          {users.map((user) => (
            <Stack key={user.id} direction={{ xs: 'column', md: 'row' }} spacing={2} alignItems={{ md: 'center' }} sx={{ p: 2, border: '1px solid', borderColor: 'divider', borderRadius: 1 }}>
              <Box sx={{ flex: 1 }}>
                <Typography>{user.firstName} {user.lastName}</Typography>
                <Typography variant="body2" color="text.secondary">{user.email}</Typography>
                <Stack direction="row" spacing={0.5} flexWrap="wrap" sx={{ mt: 1 }}>
                  {user.roles.map((role) => <Chip key={role} size="small" label={t(role)} onDelete={() => {
                    const roleData = roles.find((item) => item.name === role);
                    if (roleData) void removeRole(user.id, roleData.id);
                  }} />)}
                </Stack>
              </Box>
              <TextField select size="small" label={t("Assign role")} value="" sx={{ minWidth: 180 }} onChange={(event) => void addRole(user.id, event.target.value)}>
                {roles.map((role) => <MenuItem key={role.id} value={role.id}>{t(role.name)}</MenuItem>)}
              </TextField>
              <Stack direction="row" alignItems="center" spacing={1}>
                <Typography variant="body2">{t("Active")}</Typography>
                <Switch checked={user.isActive} onChange={() => void setActive(user)} />
              </Stack>
            </Stack>
          ))}
        </Stack>
      )}

      {tab === 1 && <Stack spacing={1}>{roles.map((role) => <Chip key={role.id} label={`${t(role.name)}${role.description ? ` - ${t(role.description)}` : ''}`} sx={{ justifyContent: 'flex-start', p: 1.5 }} />)}</Stack>}
      {tab === 2 && <Stack direction="row" spacing={1} flexWrap="wrap">{permissions.map((permission) => <Chip key={permission} label={t(permission)} sx={{ m: 0.5 }} />)}</Stack>}
      {tab === 3 && (
        <Stack spacing={2}>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField label={t("Relationship type")} value={newRelationshipType} onChange={(event) => setNewRelationshipType(event.target.value)} fullWidth />
            <Button variant="contained" onClick={() => void createRelationshipType()}>{t("Add")}</Button>
          </Stack>
          {relationshipTypes.map((type) => <Chip key={type.relationshipTypeId} label={`${t(type.name)}${type.isDirectional ? ` (${t('directional')})` : ''}`} sx={{ mr: 1, mb: 1 }} />)}
        </Stack>
      )}
      {tab === 4 && <Stack direction="row" spacing={1} flexWrap="wrap">{eventTypes.map((type) => <Chip key={type.id} label={t(type.name)} sx={{ m: 0.5 }} />)}</Stack>}
      {tab === 5 && (
        <Stack spacing={2}>
          <Stack direction="row" alignItems="center" spacing={2}>
            <Typography sx={{ flex: 1 }}>{t("Compact navigation mode")}</Typography>
            <Switch checked={compactMode} onChange={(event) => {
              setCompactMode(event.target.checked);
              localStorage.setItem('family-tree-compact', String(event.target.checked));
              window.dispatchEvent(new Event('family-tree-settings-changed'));
            }} />
          </Stack>
          <TextField select label={t("Appearance")} value={themePreference} onChange={(event) => {
            const nextTheme = event.target.value;
            setThemePreference(nextTheme);
            localStorage.setItem('family-tree-theme', nextTheme);
            window.dispatchEvent(new Event('family-tree-settings-changed'));
          }} sx={{ maxWidth: 280 }}>
            <MenuItem value="system">{t("System default")}</MenuItem>
            <MenuItem value="light">{t("Light")}</MenuItem>
            <MenuItem value="dark">{t("Dark")}</MenuItem>
          </TextField>
          <Typography variant="body2" color="text.secondary">{t("Theme and compact mode are saved in this browser and apply immediately.")}</Typography>
        </Stack>
      )}
    </PageCard>
  );
}
