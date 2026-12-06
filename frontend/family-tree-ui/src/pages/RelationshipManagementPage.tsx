import { Autocomplete, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { type SyntheticEvent, useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient, getApiErrorMessage } from '../services/apiClient';

type RelationshipTypeOption = {
  relationshipTypeId: number;
  name: string;
  description?: string;
  isDirectional?: boolean;
};

type PersonOption = {
  id: string;
  firstName: string;
  lastName: string;
  familyId?: string;
  gender?: number;
};

type RelationshipOption = {
  id: string;
  personId: string;
  relatedPersonId: string;
  relationshipType: number;
  startDate?: string;
  endDate?: string;
};

export default function RelationshipManagementPage() {
  const { t } = useLanguage();
  const [searchParams] = useSearchParams();
  const requestedPersonId = searchParams.get('personId');
  const [persons, setPersons] = useState<PersonOption[]>([]);
  const [relationshipTypeOptions, setRelationshipTypeOptions] = useState<RelationshipTypeOption[]>([]);
  const [person, setPerson] = useState<PersonOption | null>(null);
  const [relatedPerson, setRelatedPerson] = useState<PersonOption | null>(null);
  const [relationships, setRelationships] = useState<RelationshipOption[]>([]);
  const [selectedRelationship, setSelectedRelationship] = useState<RelationshipOption | null>(null);
  const [relationshipType, setRelationshipType] = useState(1);
  const [startDate, setStartDate] = useState('');
  const [endDate, setEndDate] = useState('');
  const [message, setMessage] = useState('');
  const [isUpdating, setIsUpdating] = useState(false);
  const [relationshipPath, setRelationshipPath] = useState<Array<{ id: string; name: string; label: string }>>([]);
  const [relationshipSummary, setRelationshipSummary] = useState('');
  const [pendingRelationships, setPendingRelationships] = useState<Array<{
    id: string;
    personId: string;
    relatedPersonId: string;
    relationshipType: number;
    startDate?: string | null;
    endDate?: string | null;
    relatedPersonName: string;
    matchReason?: string;
  }>>([]);
  const [autoSuggestions, setAutoSuggestions] = useState<Array<{
    id: string;
    personId: string;
    relatedPersonId: string;
    relationshipType: number;
    relatedPersonName: string;
    matchReason: string;
  }>>([]);

  useEffect(() => {
    const loadPersons = async () => {
      try {
        const response = await apiClient.get<PersonOption[]>('/Persons', {
          params: { pageNumber: 1, pageSize: 500 }
        });
        setPersons(response.data);
      } catch {
        setMessage(t("Unable to load persons. Please refresh and try again."));
      }
    };

    const loadRelationshipTypes = async () => {
      try {
        const response = await apiClient.get<RelationshipTypeOption[]>('/Relationships/types');
        const basicTypes = new Set([
          'father', 'mother', 'parent', 'son', 'daughter', 'child',
          'brother', 'sister', 'halfbrother', 'halfsister',
          'stepfather', 'stepmother', 'stepchild', 'adoptiveparent',
          'adoptedchild', 'guardian', 'biologicalchild', 'fosterchild', 'sibling'
        ]);
        const rows = (response.data ?? [])
          .filter((type) => basicTypes.has(type.name.replace(/\s+/g, '').toLowerCase()))
          .sort((a, b) => a.relationshipTypeId - b.relationshipTypeId);
        setRelationshipTypeOptions(rows);
      } catch {
        setRelationshipTypeOptions([]);
      }
    };

    void loadPersons();
    void loadRelationshipTypes();
  }, []);

  const dedupeRelationships = (items: RelationshipOption[]) => {
    const unique = new Map<string, RelationshipOption>();

    items.forEach((item) => {
      const pair = [item.personId, item.relatedPersonId].sort();
      const key = `${pair[0]}|${pair[1]}|${item.relationshipType}`;
      if (!unique.has(key)) {
        unique.set(key, item);
      }
    });

    return Array.from(unique.values());
  };

  const normalizeRelationshipList = (personId: string, items: RelationshipOption[]) => dedupeRelationships(
    (items ?? [])
      .filter((item) => item.personId !== item.relatedPersonId)
      .map((item) => {
        if (item.personId === personId) {
          return { ...item, relatedPersonId: item.relatedPersonId };
        }

        if (item.relatedPersonId === personId) {
          return {
            ...item,
            personId: personId,
            relatedPersonId: item.personId
          };
        }

        return item;
      })
      .filter((item) => item.personId === personId || item.relatedPersonId === personId)
      .map((item) => ({ ...item, relatedPersonId: item.relatedPersonId === personId ? item.personId : item.relatedPersonId }))
  );

  const loadRelationships = async (personId: string) => {
    try {
      const response = await apiClient.get<RelationshipOption[]>(`/Relationships/person/${personId}`, {
        params: { pageNumber: 1, pageSize: 100 }
      });
      setRelationships(normalizeRelationshipList(personId, response.data ?? []));
    } catch {
      setRelationships([]);
    }
  };

  useEffect(() => {
    if (!requestedPersonId || person || persons.length === 0) return;

    const requestedPerson = persons.find((candidate) => candidate.id === requestedPersonId);
    if (requestedPerson) {
      setPerson(requestedPerson);
      void loadRelationships(requestedPerson.id);
    }
  }, [persons, person, requestedPersonId]);

  const handleSelectRelationship = (rel: RelationshipOption | null) => {
    setSelectedRelationship(rel);
    if (rel) {
      setRelationshipType(rel.relationshipType);
      setStartDate(rel.startDate ? rel.startDate.split('T')[0] : '');
      setEndDate(rel.endDate ? rel.endDate.split('T')[0] : '');
      const relPerson = persons.find((p) => p.id === rel.relatedPersonId && p.id !== person?.id);
      setRelatedPerson(relPerson || null);
      setIsUpdating(true);
    }
  };

  const handleSelectPerson = (_event: SyntheticEvent, selectedPerson: PersonOption | null) => {
    setPerson(selectedPerson);
    setSelectedRelationship(null);
    setIsUpdating(false);
    setRelationships([]);
    if (selectedPerson) {
      void loadRelationships(selectedPerson.id);
    }
    if (selectedPerson && relatedPerson?.id === selectedPerson.id) {
      setRelatedPerson(null);
    }
  };

  const resetForm = () => {
    setSelectedRelationship(null);
    setRelatedPerson(null);
    setRelationshipType(1);
    setStartDate('');
    setEndDate('');
    setIsUpdating(false);
  };

  const queueRelationshipForApproval = () => {
    if (!person || !relatedPerson) {
      setMessage(t("Please select both person and related person before approving."));
      return;
    }

    const nextItem = {
      id: `${person.id}-${relatedPerson.id}-${Date.now()}`,
      personId: person.id,
      relatedPersonId: relatedPerson.id,
      relationshipType,
      startDate: startDate ? new Date(startDate).toISOString() : null,
      endDate: endDate ? new Date(endDate).toISOString() : null,
      relatedPersonName: `${relatedPerson.firstName} ${relatedPerson.lastName}`.trim(),
      matchReason: 'Manual approval queued by user.'
    };

    setPendingRelationships((current) => [...current, nextItem]);
    setMessage(t("Relationship added to approval queue."));
    resetForm();
  };

  const approvePendingRelationship = async (item: { id: string; personId: string; relatedPersonId: string; relationshipType: number; startDate?: string | null; endDate?: string | null }) => {
    try {
      await apiClient.post(`/Relationships/person/${item.personId}/confirm-relationships`, {
        confirmedRelationships: [{
          relatedPersonId: item.relatedPersonId,
          relationshipType: item.relationshipType,
          startDate: item.startDate ?? null,
          endDate: item.endDate ?? null,
          notes: 'Confirmed by user'
        }]
      });

      setPendingRelationships((current) => current.filter((entry) => entry.id !== item.id));
      setMessage(t("Relationship approved and saved to the database."));
      if (person) {
        await loadRelationships(person.id);
      }
    } catch (error: any) {
      const payload = error?.response?.data;
      const apiMessage = typeof payload === 'string'
        ? payload
        : payload?.message ?? payload?.title ?? payload?.error ?? 'Unable to confirm relationship.';
      setMessage(apiMessage);
    }
  };

  const cancelPendingRelationship = (itemId: string) => {
    setPendingRelationships((current) => current.filter((entry) => entry.id !== itemId));
    setMessage(t("Relationship request cancelled."));
  };

  const normalizeText = (value: string) => value.trim().toLowerCase();

  const getRelationshipDisplayLabel = (relationshipType: number, matchReason?: string) => {
    const normalizedReason = (matchReason ?? '').toLowerCase();
    if (normalizedReason.includes('father-in-law')) return 'Father-in-law';
    if (normalizedReason.includes('mother-in-law')) return 'Mother-in-law';
    return relationshipTypeOptions.find((option) => option.relationshipTypeId === relationshipType)?.name ?? 'Relationship';
  };

  const formatPersonName = (personData?: Partial<PersonOption> | null) => {
    if (!personData) return 'Unknown';
    return `${personData.firstName ?? ''} ${personData.lastName ?? ''}`.trim() || 'Unknown';
  };

  const getRelationshipTypeLabel = (relationshipType: string | number | undefined, fallback = 'Relationship') => {
    if (relationshipType === undefined || relationshipType === null || relationshipType === '') {
      return fallback;
    }

    const normalized = typeof relationshipType === 'number'
      ? relationshipType
      : Number(relationshipType);

    if (Number.isFinite(normalized) && normalized > 0) {
      const match = relationshipTypeOptions.find((item) => item.relationshipTypeId === normalized);
      return match?.name ?? fallback;
    }

    const text = String(relationshipType).trim();
    return text || fallback;
  };

  const buildRelationshipSummary = (startPerson: PersonOption | null, targetPerson: PersonOption | null, path: Array<{ id: string; name: string; label: string }>) => {
    if (!startPerson || !targetPerson || path.length === 0) {
      return '';
    }

    const pathLabels = path.map((segment) => segment.label).filter(Boolean);
    const sideLabel = pathLabels.includes('Brother') || pathLabels.includes('Sister') || pathLabels.includes('Sibling')
      ? (startPerson.gender === 1 ? 'nephew' : 'niece')
      : pathLabels.includes('Cousin')
        ? 'cousin'
        : pathLabels.includes('Mother') || pathLabels.includes('Father')
          ? 'parent'
          : pathLabels.includes('Child') || pathLabels.includes('Son') || pathLabels.includes('Daughter')
            ? 'child'
            : 'relative';

    if (sideLabel === 'nephew' || sideLabel === 'niece') {
      return `${formatPersonName(targetPerson)} is your ${sideLabel}`;
    }

    if (sideLabel === 'cousin') {
      return `${formatPersonName(targetPerson)} is your ${path.length >= 6 ? 'second cousin' : 'cousin'}`;
    }

    if (sideLabel === 'parent') {
      return `${formatPersonName(targetPerson)} is your ${pathLabels.includes('Mother') ? 'mother' : 'father'}`;
    }

    if (sideLabel === 'child') {
      return `${formatPersonName(targetPerson)} is your ${pathLabels.includes('Daughter') ? 'daughter' : 'son'}`;
    }

    return `${formatPersonName(targetPerson)} is related to you through ${pathLabels.join(' → ')}`;
  };

  const findRelationshipPath = async () => {
    if (!person || !relatedPerson) {
      setMessage(t("Please select both person and related person before finding a relationship."));
      setRelationshipPath([]);
      setRelationshipSummary('');
      return;
    }

    if (person.id === relatedPerson.id) {
      setRelationshipPath([{ id: person.id, name: formatPersonName(person), label: 'Self' }]);
      setRelationshipSummary(`${formatPersonName(person)} is the same person.`);
      return;
    }

    try {
      const [startRelationships, targetRelationships] = await Promise.all([
        apiClient.get<Array<{ id: string; personId: string; relatedPersonId: string; relationshipType: string | number }>>(`/Relationships/person/${person.id}`),
        apiClient.get<Array<{ id: string; personId: string; relatedPersonId: string; relationshipType: string | number }>>(`/Relationships/person/${relatedPerson.id}`)
      ]);

      const adjacency = new Map<string, Array<{ personId: string; relatedPersonId: string; relationshipType: string | number; label: string }>>();
      const addEdge = (fromId: string, toId: string, relationshipType: string | number) => {
        const label = getRelationshipTypeLabel(relationshipType, 'Related');
        const current = adjacency.get(fromId) ?? [];
        current.push({ personId: fromId, relatedPersonId: toId, relationshipType, label });
        adjacency.set(fromId, current);
      };

      const allRelationships = [...(startRelationships.data ?? []), ...(targetRelationships.data ?? [])];
      for (const relation of allRelationships) {
        if (!relation.personId || !relation.relatedPersonId) continue;
        addEdge(relation.personId, relation.relatedPersonId, relation.relationshipType);
        addEdge(relation.relatedPersonId, relation.personId, relation.relationshipType);
      }

      const queue: Array<{ personId: string; path: Array<{ id: string; name: string; label: string }> }> = [{
        personId: person.id,
        path: [{ id: person.id, name: formatPersonName(person), label: 'Self' }]
      }];
      const visited = new Set<string>([person.id]);
      const previous = new Map<string, { from: string; label: string }>();

      while (queue.length > 0) {
        const current = queue.shift();
        if (!current) break;

        if (current.personId === relatedPerson.id) {
          const path = current.path;
          setRelationshipPath(path);
          setRelationshipSummary(buildRelationshipSummary(person, relatedPerson, path));
          return;
        }

        const neighbors = adjacency.get(current.personId) ?? [];
        for (const neighbor of neighbors) {
          if (visited.has(neighbor.relatedPersonId)) continue;

          const nextPerson = persons.find((candidate) => candidate.id === neighbor.relatedPersonId);
          if (!nextPerson) continue;

          visited.add(neighbor.relatedPersonId);
          previous.set(neighbor.relatedPersonId, { from: current.personId, label: neighbor.label });

          const nextPath = [
            ...current.path,
            { id: nextPerson.id, name: `${nextPerson.firstName} ${nextPerson.lastName}`.trim(), label: neighbor.label }
          ];

          queue.push({ personId: neighbor.relatedPersonId, path: nextPath });
        }
      }

      const fallbackPath = [
        { id: person.id, name: formatPersonName(person), label: 'Self' },
        { id: relatedPerson.id, name: formatPersonName(relatedPerson), label: 'Related' }
      ];
      setRelationshipPath(fallbackPath);
      setRelationshipSummary(`${formatPersonName(relatedPerson)} is related to ${formatPersonName(person)} through the family network.`);
    } catch {
      setRelationshipPath([]);
      setRelationshipSummary('');
      setMessage(t("Unable to calculate the relationship path for the selected people."));
    }
  };

  const normalizeRelationshipType = (value: string | number | undefined): number => {
    if (typeof value === 'number' && Number.isFinite(value)) return value;
    if (typeof value === 'string') {
      const trimmed = value.trim();
      const normalized = trimmed.replace(/\s+/g, '').toLowerCase();

      const index = relationshipTypeOptions.findIndex((type) => type.name.replace(/\s+/g, '').toLowerCase() === normalized);
      if (index >= 0) return relationshipTypeOptions[index].relationshipTypeId;

      const enumValue = Number(trimmed);
      if (Number.isFinite(enumValue)) return enumValue;

      return 0;
    }
    return 0;
  };

  const loadAutoRelationshipSuggestions = async () => {
    if (!person) {
      setMessage(t("Please select a person before loading auto relationship suggestions."));
      return;
    }

    try {
      const [treeResponse, siblingResponse, currentRelationshipsResponse, ancestorGenerationsResponse] = await Promise.all([
        apiClient.get<{ nodes?: Array<{ generation: number; person?: Partial<PersonOption> }> }>(`/Persons/${person.id}/tree`, {
          params: { direction: 'both', generations: 5 }
        }),
        apiClient.get<PersonOption[]>(`/Persons/${person.id}/siblings`),
        apiClient.get<Array<{ personId: string; relatedPersonId: string; relationshipType: string | number }>>(`/Relationships/person/${person.id}`),
        apiClient.get<Array<{ generation: number; persons: PersonOption[] }>>(`/Persons/${person.id}/ancestor-generations`, {
          params: { maxGenerations: 5 }
        })
      ]);

      const spouseIds = new Set<string>();
      for (const relationship of currentRelationshipsResponse.data ?? []) {
        const relationshipType = normalizeRelationshipType(relationship.relationshipType);
        const relatedPersonId = relationship.personId === person.id ? relationship.relatedPersonId : relationship.personId;
        if (relatedPersonId === person.id || !relatedPersonId) continue;

        if ([7, 8, 16, 17].includes(relationshipType)) {
          spouseIds.add(relatedPersonId);
        }
      }

      const spousePeople = persons.filter((candidate) => spouseIds.has(candidate.id));
      const spouseFamilyNames = new Set(spousePeople.map((spouse) => normalizeText(spouse.lastName)).filter(Boolean));
      const spouseFamilyIds = new Set(
        spousePeople
          .map((spouse) => spouse.familyId)
          .filter((familyId): familyId is string => Boolean(familyId))
      );

      const treeNodes = (treeResponse.data.nodes ?? []).filter((node) => node.person && node.person.id && node.person.id !== person.id);
      const siblingPeople = siblingResponse.data ?? [];
      const familyTreePeople: Array<PersonOption & { generation: number }> = treeNodes
        .map((node) => ({ ...node.person, generation: Number(node.generation ?? 0) }))
        .filter((candidate): candidate is PersonOption & { generation: number } => Boolean(candidate?.id) && Number.isFinite(candidate.generation) && candidate.id !== person.id);

      const knownParentIds = new Set<string>();
      const knownGrandparentIds = new Set<string>();
      const actualAncestorIdsByGeneration = new Map<number, Set<string>>();
      const parentRelationshipTypes = new Set([1, 2, 14, 20, 21, 23]);

      for (const generation of ancestorGenerationsResponse.data ?? []) {
        const generationNumber = Number(generation.generation ?? 0);
        const generationIds = new Set<string>();
        for (const personCandidate of generation.persons ?? []) {
          if (personCandidate?.id) {
            generationIds.add(personCandidate.id);
          }
        }
        if (generationIds.size > 0) {
          actualAncestorIdsByGeneration.set(generationNumber, generationIds);
        }
      }

      for (const relationship of currentRelationshipsResponse.data ?? []) {
        const relationshipType = normalizeRelationshipType(relationship.relationshipType);
        const relatedPersonId = relationship.personId === person.id ? relationship.relatedPersonId : relationship.personId;
        if (!relatedPersonId || relatedPersonId === person.id) continue;

        if (parentRelationshipTypes.has(relationshipType)) {
          knownParentIds.add(relatedPersonId);
        }
      }

      for (const parentId of [...knownParentIds]) {
        for (const relationship of currentRelationshipsResponse.data ?? []) {
          const relationshipType = normalizeRelationshipType(relationship.relationshipType);
          const relatedPersonId = relationship.personId === parentId ? relationship.relatedPersonId : relationship.personId;
          if (!relatedPersonId || relatedPersonId === parentId) continue;
          if (parentRelationshipTypes.has(relationshipType) && relationship.personId === parentId) {
            knownGrandparentIds.add(relatedPersonId);
          }
        }
      }

      const byGeneration = new Map<number, Array<PersonOption & { generation?: number }>>();
      for (const candidate of familyTreePeople) {
        const generation = Number(candidate.generation ?? 0);
        const bucket = byGeneration.get(generation) ?? [];
        bucket.push(candidate as PersonOption & { generation?: number });
        byGeneration.set(generation, bucket);
      }

      const directParentIds = new Set(
        [...knownParentIds]
      );

      const isCandidateInSpouseFamily = (candidate: Partial<PersonOption> & { generation?: number }) => {
        if (!candidate) return false;
        if (candidate.familyId && spouseFamilyIds.has(candidate.familyId)) return true;
        if (candidate.lastName && spouseFamilyNames.has(normalizeText(candidate.lastName))) return true;
        return false;
      };

      const parentCandidates = (byGeneration.get(1) ?? []).concat(byGeneration.get(2) ?? []);
      const grandparentCandidates = byGeneration.get(2) ?? [];
      const suggestions: Array<{
        id: string;
        personId: string;
        relatedPersonId: string;
        relationshipType: number;
        relatedPersonName: string;
        matchReason: string;
      }> = [];
      const seenPairs = new Set<string>();

      const addSuggestion = (relatedPerson: PersonOption, relationshipType: number, reason: string) => {
        const key = `${person.id}:${relatedPerson.id}:${relationshipType}`;
        if (seenPairs.has(key)) return;
        seenPairs.add(key);

        suggestions.push({
          id: `${person.id}-${relatedPerson.id}-${relationshipType}-${Date.now()}`,
          personId: person.id,
          relatedPersonId: relatedPerson.id,
          relationshipType,
          relatedPersonName: formatPersonName(relatedPerson),
          matchReason: reason
        });
      };

      const spouseParentRules = [
        {
          relationshipType: relationshipTypeOptions.find((option) => option.name === 'FatherInLaw' || option.name === 'Father-in-law' || option.name === 'FatherInLaw')?.relationshipTypeId ?? 33,
          targetGender: 1,
          label: 'Father-in-law',
          generation: 1
        },
        {
          relationshipType: relationshipTypeOptions.find((option) => option.name === 'MotherInLaw' || option.name === 'Mother-in-law' || option.name === 'MotherInLaw')?.relationshipTypeId ?? 34,
          targetGender: 2,
          label: 'Mother-in-law',
          generation: 1
        }
      ];

      const preferSpouseSideParent = (candidate: Partial<PersonOption> & { generation?: number }) => {
        if (!candidate.lastName) return 0;
        return spouseFamilyNames.size > 0 && spouseFamilyNames.has(normalizeText(candidate.lastName)) ? 1 : 0;
      };

      for (const rule of spouseParentRules) {
        const matches = [...(familyTreePeople ?? [])]
          .filter((candidate) => {
            const candidateGeneration = Number(candidate.generation ?? 0);
            if (!candidate.id) return false;
            if (candidateGeneration !== rule.generation) return false;
            if (typeof candidate.gender === 'number' && candidate.gender !== rule.targetGender) return false;
            if (directParentIds.has(candidate.id)) return false;
            if (!isCandidateInSpouseFamily(candidate)) return false;
            return !pendingRelationships.some((entry) => entry.personId === person.id && entry.relatedPersonId === candidate.id && entry.relationshipType === rule.relationshipType);
          })
          .sort((a, b) => preferSpouseSideParent(b) - preferSpouseSideParent(a));

        for (const match of matches) {
          addSuggestion(
            match as PersonOption,
            rule.relationshipType,
            `${rule.label} inferred from the spouse side of the family tree; reason: this person matches the selected person's spouse family and appears in the current tree structure.`
          );
        }
      }

      const parentTypeRules = [
        { relationshipType: relationshipTypeOptions.find((option) => option.name === 'Father')?.relationshipTypeId ?? 1, targetGender: 1, label: 'Father', generation: 1 },
        { relationshipType: relationshipTypeOptions.find((option) => option.name === 'Mother')?.relationshipTypeId ?? 2, targetGender: 2, label: 'Mother', generation: 1 },
        { relationshipType: relationshipTypeOptions.find((option) => option.name === 'GrandFather')?.relationshipTypeId ?? 9, targetGender: 1, label: 'Grandfather', generation: 2 },
        { relationshipType: relationshipTypeOptions.find((option) => option.name === 'GrandMother')?.relationshipTypeId ?? 10, targetGender: 2, label: 'Grandmother', generation: 2 }
      ];

      for (const rule of parentTypeRules) {
        const matches = familyTreePeople.filter(
          (candidate): candidate is PersonOption & { generation: number } => {
            if (!candidate.id) return false;
            if (typeof candidate.gender === 'number' && candidate.gender !== rule.targetGender) return false;
            if (candidate.id === person.id) return false;

            const actualAncestorIds = actualAncestorIdsByGeneration.get(rule.generation) ?? new Set<string>();
            const isActualAncestor = actualAncestorIds.has(candidate.id);
            const isKnownAncestor = rule.generation === 1 ? knownParentIds.has(candidate.id) : knownGrandparentIds.has(candidate.id);

            if ((rule.generation === 1 && !(isKnownAncestor || isActualAncestor)) || (rule.generation === 2 && !(isKnownAncestor || isActualAncestor))) return false;
            return !pendingRelationships.some((entry) => entry.personId === person.id && entry.relatedPersonId === candidate.id && entry.relationshipType === rule.relationshipType);
          }
        );

        for (const match of matches) {
          addSuggestion(
            match,
            rule.relationshipType,
            `${rule.label} inferred from the current family tree at generation ${rule.generation}; reason: node appeared in the selected person's actual ancestor structure.`
          );
        }
      }

      const siblingRules = [
        { relationshipType: relationshipTypeOptions.find((option) => option.name === 'Brother')?.relationshipTypeId ?? 5, targetGender: 1, label: 'Brother' },
        { relationshipType: relationshipTypeOptions.find((option) => option.name === 'Sister')?.relationshipTypeId ?? 6, targetGender: 2, label: 'Sister' }
      ];

      for (const rule of siblingRules) {
        const matches = (siblingPeople ?? []).filter((candidate) => {
          if (candidate.id === person.id) return false;
          if (typeof candidate.gender === 'number' && candidate.gender !== rule.targetGender) return false;
          if (knownParentIds.has(candidate.id)) return false;
          return !pendingRelationships.some((entry) => entry.personId === person.id && entry.relatedPersonId === candidate.id && entry.relationshipType === rule.relationshipType);
        });

        for (const match of matches) {
          addSuggestion(
            match,
            rule.relationshipType,
            `${rule.label} inferred from the current tree sibling set; reason: same shared family structure with the selected person.`
          );
        }
      }

      if (suggestions.length === 0 && grandparentCandidates.length > 0) {
        const fallback = grandparentCandidates[0];
        if (fallback) {
          const fallbackType = fallback.gender === 1
            ? (relationshipTypeOptions.find((option) => option.name === 'GrandFather')?.relationshipTypeId ?? 9)
            : (relationshipTypeOptions.find((option) => option.name === 'GrandMother')?.relationshipTypeId ?? 10);
          addSuggestion(fallback, fallbackType, 'Grandparent inferred from the selected person’s tree generation; no exact match was found from the current relation set.');
        }
      }

      setAutoSuggestions(suggestions);

      if (suggestions.length === 0) {
        setMessage(t("No tree-aware relationship suggestions were found for the selected person."));
        return;
      }

      setMessage(`Found ${suggestions.length} tree-aware relationship suggestion(s) for approval.`);
    } catch {
      setAutoSuggestions([]);
      setMessage(t("Unable to load tree-aware relationship suggestions from the current family tree."));
    }
  };

  const addAutoSuggestionToApproval = (suggestion: { id: string; personId: string; relatedPersonId: string; relationshipType: number; relatedPersonName: string; matchReason: string }) => {
    setPendingRelationships((current) => {
      const exists = current.some((entry) => entry.personId === suggestion.personId && entry.relatedPersonId === suggestion.relatedPersonId && entry.relationshipType === suggestion.relationshipType);
      if (exists) return current;

      return [
        ...current,
        {
          id: suggestion.id,
          personId: suggestion.personId,
          relatedPersonId: suggestion.relatedPersonId,
          relationshipType: suggestion.relationshipType,
          startDate: null,
          endDate: null,
          relatedPersonName: suggestion.relatedPersonName,
          matchReason: suggestion.matchReason
        }
      ];
    });
  };

  const relatedPersonOptions = useMemo(() => {
    if (!person) {
      return persons;
    }

    return persons.filter((option) => option.id !== person.id);
  }, [person, persons]);

  const addRelationship = async () => {
    if (!person || !relatedPerson) {
      setMessage(t("Please select both person and related person."));
      return;
    }

    try {
      await apiClient.post('/Relationships', {
        personId: person.id,
        relatedPersonId: relatedPerson.id,
        relationshipType,
        startDate: startDate ? new Date(startDate).toISOString() : null,
        endDate: endDate ? new Date(endDate).toISOString() : null
      });
      setMessage(t("Relationship created successfully."));
      await loadRelationships(person.id);
      resetForm();
    } catch (error: any) {
      setMessage(getApiErrorMessage(error) ?? 'Unable to create relationship. Please verify your input and permissions.');
    }
  };

  const confirmRelationship = async () => {
    if (!person || !relatedPerson) {
      setMessage(t("Please select both person and related person before confirming."));
      return;
    }

    try {
      await apiClient.post(`/Relationships/person/${person.id}/confirm-relationships`, {
        confirmedRelationships: [{
          relatedPersonId: relatedPerson.id,
          relationshipType,
          startDate: startDate ? new Date(startDate).toISOString() : null,
          endDate: endDate ? new Date(endDate).toISOString() : null,
          notes: 'Confirmed by user'
        }]
      });

      setMessage(t("Relationship confirmed and saved successfully."));
      await loadRelationships(person.id);
      resetForm();
    } catch (error: any) {
      setMessage(getApiErrorMessage(error) ?? 'Unable to confirm relationship.');
    }
  };

  const updateRelationship = async () => {
    if (!selectedRelationship || !person) return;

    try {
      await apiClient.put(`/Relationships/${selectedRelationship.id}`, {
        relationshipType,
        startDate: startDate ? new Date(startDate).toISOString() : null,
        endDate: endDate ? new Date(endDate).toISOString() : null
      });
      setMessage(t("Relationship updated successfully."));
      await loadRelationships(person.id);
      resetForm();
    } catch (error: any) {
      setMessage(getApiErrorMessage(error) ?? 'Unable to update relationship.');
    }
  };

  const getPersonName = (personId: string) => {
    const match = persons.find((p) => p.id === personId);
    return match ? `${match.firstName} ${match.lastName}`.trim() : 'Unknown';
  };

  return (
    <PageCard title={t("Relationship Management")}>
      <Stack spacing={2}>
        <Typography variant="h6">{isUpdating ? 'Update Relationship' : 'Create New Relationship'}</Typography>
        <Typography color="text.secondary">
          Record parent, child, or fallback sibling links here. Create spouse links through Marriage Management.
        </Typography>
        <Autocomplete
          options={persons}
          value={person}
          onChange={handleSelectPerson}
          getOptionLabel={(option) => `${option.firstName} ${option.lastName}`.trim()}
          isOptionEqualToValue={(option, value) => option.id === value.id}
          renderInput={(params) => <TextField {...params} label={t("Person Name")} fullWidth />}
        />

        {person && !isUpdating && relationships.length > 0 && (
          <Autocomplete
            options={relationships}
            value={selectedRelationship}
            onChange={(_, value) => handleSelectRelationship(value)}
            getOptionLabel={(option) => {
              const label = getRelationshipDisplayLabel(option.relationshipType);
              const relatedName = getPersonName(option.relatedPersonId);
              return `${label} - ${relatedName}`;
            }}
            isOptionEqualToValue={(option, value) => option.id === value.id || (`${option.personId}|${option.relatedPersonId}|${option.relationshipType}` === `${value.personId}|${value.relatedPersonId}|${value.relationshipType}`)}
            renderInput={(params) => <TextField {...params} label={t("Select Relationship to Update")} fullWidth />}
          />
        )}

        <Autocomplete
          options={relatedPersonOptions}
          value={relatedPerson}
          onChange={(_, value) => setRelatedPerson(value)}
          getOptionLabel={(option) => `${option.firstName} ${option.lastName}`.trim()}
          isOptionEqualToValue={(option, value) => option.id === value.id}
          renderInput={(params) => <TextField {...params} label={t("Related Person Name")} fullWidth />}
        />
        <TextField
          select
          label={t("Relationship Type")}
          value={relationshipType}
          onChange={(e) => setRelationshipType(Number(e.target.value))}
          fullWidth
        >
          {relationshipTypeOptions.map((option) => (
            <MenuItem key={option.relationshipTypeId} value={option.relationshipTypeId}>{option.name}</MenuItem>
          ))}
        </TextField>
        <TextField
          type="date"
          label={t("Start Date (e.g., Wedding Date)")}
          value={startDate}
          onChange={(e) => setStartDate(e.target.value)}
          fullWidth
          InputLabelProps={{ shrink: true }}
        />
        <TextField
          type="date"
          label={t("End Date (e.g., Divorce/Separation Date)")}
          value={endDate}
          onChange={(e) => setEndDate(e.target.value)}
          fullWidth
          InputLabelProps={{ shrink: true }}
        />

        <Stack direction="row" spacing={1}>
          {isUpdating ? (
            <>
              <Button variant="contained" color="success" onClick={updateRelationship} fullWidth>{t("Update Relationship")}</Button>
              <Button variant="outlined" onClick={resetForm}>{t("Cancel")}</Button>
            </>
          ) : (
            <>
              <Button variant="contained" onClick={addRelationship} fullWidth>{t("Add Relationship")}</Button>
              <Button variant="outlined" color="success" onClick={confirmRelationship} fullWidth>{t("Confirm Relationship")}</Button>
              <Button variant="outlined" onClick={queueRelationshipForApproval} fullWidth>{t("Add to Approval Queue")}</Button>
              <Button variant="outlined" onClick={loadAutoRelationshipSuggestions} fullWidth>{t("Auto Relationship Suggestions")}</Button>
              <Button variant="contained" color="secondary" onClick={() => void findRelationshipPath()} fullWidth>{t("Find Relationship")}</Button>
            </>
          )}
        </Stack>

        {relationshipPath.length > 0 && (
          <Stack spacing={1} sx={{ mt: 2, border: '1px solid rgba(0,0,0,0.12)', borderRadius: 1, p: 2, background: 'linear-gradient(180deg, #f8fafc 0%, #ffffff 100%)' }}>
            <Typography variant="subtitle2">{t("Relationship Path")}</Typography>
            <Stack spacing={0.5} alignItems="center">
              {relationshipPath.map((step, index) => (
                <Stack key={`${step.id}-${index}`} spacing={0.25} alignItems="center">
                  <Typography variant="body2" sx={{ fontWeight: 600 }}>{step.name}</Typography>
                  {index < relationshipPath.length - 1 && (
                    <>
                      <Typography variant="caption" color="primary" sx={{ fontWeight: 700, textTransform: 'uppercase' }}>{step.label}</Typography>
                      <Typography variant="caption" sx={{ color: 'text.secondary' }}>▼</Typography>
                    </>
                  )}
                </Stack>
              ))}
            </Stack>
            {relationshipSummary && (
              <Typography variant="subtitle2" color="primary.main" sx={{ mt: 1, fontWeight: 700 }}>
                {relationshipSummary}
              </Typography>
            )}
          </Stack>
        )}

        {autoSuggestions.length > 0 && (
          <Stack spacing={1} sx={{ mt: 2, border: '1px solid rgba(0,0,0,0.12)', borderRadius: 1, p: 2 }}>
            <Typography variant="subtitle2">{t("Auto Relationship Suggestions")}</Typography>
            {autoSuggestions.map((suggestion) => (
              <Stack key={suggestion.id} direction="row" spacing={1} alignItems="center" justifyContent="space-between">
                <Stack>
                  <Typography variant="body2">
                    {getRelationshipDisplayLabel(suggestion.relationshipType, suggestion.matchReason)}: {suggestion.relatedPersonName}
                  </Typography>
                  <Typography variant="caption" color="text.secondary">{suggestion.matchReason}</Typography>
                </Stack>
                <Button size="small" variant="contained" color="success" onClick={() => addAutoSuggestionToApproval(suggestion)}>{t("Add to Approval")}</Button>
              </Stack>
            ))}
          </Stack>
        )}

        {pendingRelationships.length > 0 && (
          <Stack spacing={1} sx={{ mt: 2, border: '1px solid rgba(0,0,0,0.12)', borderRadius: 1, p: 2 }}>
            <Typography variant="subtitle2">{t("Pending relationship approvals")}</Typography>
            {pendingRelationships.map((item) => (
              <Stack key={item.id} spacing={0.5} sx={{ border: '1px solid rgba(0,0,0,0.08)', borderRadius: 1, p: 1 }}>
                <Stack direction="row" spacing={1} alignItems="center" justifyContent="space-between">
                  <Typography variant="body2">
                    {getRelationshipDisplayLabel(item.relationshipType, item.matchReason)}: {item.relatedPersonName}
                  </Typography>
                  <Stack direction="row" spacing={1}>
                    <Button size="small" variant="contained" color="success" onClick={() => void approvePendingRelationship(item)}>{t("Approve")}</Button>
                    <Button size="small" variant="outlined" color="error" onClick={() => cancelPendingRelationship(item.id)}>{t("Cancel")}</Button>
                  </Stack>
                </Stack>
                {item.matchReason && (
                  <Typography variant="caption" color="text.secondary">Reason: {item.matchReason}</Typography>
                )}
              </Stack>
            ))}
          </Stack>
        )}

        {message && <Typography color={message.includes('Unable') || message.includes('cancel') || message.includes('before') ? 'error' : 'success'}>{message}</Typography>}
      </Stack>
    </PageCard>
  );
}
