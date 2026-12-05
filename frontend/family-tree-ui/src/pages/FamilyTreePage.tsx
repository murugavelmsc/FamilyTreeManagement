import { Autocomplete, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Menu, MenuItem, Stack, TextField, Tooltip, Typography } from '@mui/material';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import type { MouseEvent } from 'react';
import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import dagre from 'dagre';
import { Background, Controls, Handle, MiniMap, Position, ReactFlow, type Edge, type Node, type NodeProps, type ReactFlowInstance } from '@xyflow/react';
import '@xyflow/react/dist/style.css';
import PageCard from '../components/PageCard';
import FamilyTreeAlternativeViews, { type FamilyTreeDisplayMode } from '../components/FamilyTreeAlternativeViews';
import { apiClient } from '../services/apiClient';
import { getAccessToken } from '../services/tokenStore';

type PersonAttributes = {
  personId: string;
  gender: string;
  dateOfBirth?: string;
  phone?: string;
  email?: string;
  profileImage?: string;
  currentLocation?: string;
  relationships?: Array<{
    RelationshipType: string;
    StartDate?: string;
    EndDate?: string;
    RelatedPersonName?: string;
  }>;
};

type TreeNode = {
  name: string;
  attributes?: PersonAttributes;
  children?: TreeNode[];
  hiddenChildrenCount?: number;
  treeRole?: 'parent' | 'spouse' | 'child' | 'sibling';
};

type TreeRelationship = {
  id: string;
  personId: string;
  relatedPersonId: string;
  relationshipType: string | number;
};

type FamilyRealtimeEvent = {
  eventName: string;
  entityId?: string;
  data?: {
    personId?: string;
    relatedPersonId?: string;
    relationshipType?: number;
    relatedPersonName?: string;
    displayName?: string;
    firstName?: string;
    lastName?: string;
  };
};

type FamilyOption = {
  id: string;
  familyName: string;
};

type PersonOption = {
  id: string;
  firstName: string;
  middleName?: string;
  lastName: string;
  gender?: number;
  displayName?: string;
};

type TreeView = 'full' | 'ancestors' | 'descendants' | 'family';

type AncestorGeneration = {
  generation: number;
  persons: PersonOption[];
};

const fallbackTree: TreeNode[] = [
  {
    name: 'Natesa Mudaliar',
    attributes: { personId: 'fallback-root', gender: 'Male', currentLocation: 'Current location', phone: 'N/A', dateOfBirth: '1950-01-01' },
    children: [
      {
        name: 'Sethu Ammal',
        attributes: { personId: 'fallback-spouse', gender: 'Female', currentLocation: 'Current location', phone: 'N/A', dateOfBirth: '1955-01-01' },
        children: [
          {
            name: 'Jayalakshmi Natesan',
            attributes: { personId: 'fallback-child-1', gender: 'Female', currentLocation: 'Current location', phone: 'N/A', dateOfBirth: '1975-01-01' }
          },
          {
            name: 'Sadagopan Natesan',
            attributes: { personId: 'fallback-child-2', gender: 'Male', currentLocation: 'Current location', phone: 'N/A', dateOfBirth: '1978-01-01' }
          },
          {
            name: 'Sambandam Natesan',
            attributes: { personId: 'fallback-child-3', gender: 'Male', currentLocation: 'Current location', phone: 'N/A', dateOfBirth: '1982-01-01' }
          }
        ]
      }
    ]
  }
];

const getDisplayName = (person?: Partial<PersonOption> | { firstName?: string; middleName?: string; lastName?: string; displayName?: string } | null) => {
  if (!person) return '';
  const explicitName = person.displayName?.trim();
  if (explicitName) return explicitName;

  const fullName = [person.firstName, person.middleName, person.lastName]
    .filter(Boolean)
    .join(' ')
    .replace(/\s+/g, ' ')
    .trim();

  return fullName;
};

const updateTreeNode = (nodes: TreeNode[], personId: string, name: string): TreeNode[] => nodes.map((node) => ({
  ...node,
  name: node.attributes?.personId === personId ? name : node.name,
  children: node.children ? updateTreeNode(node.children, personId, name) : undefined
}));

const updateTreeRelationship = (nodes: TreeNode[], parentId: string, childId: string, childName: string, remove: boolean): TreeNode[] => nodes.map((node) => {
  if (node.attributes?.personId === parentId) {
    const children = node.children ?? [];
    return { ...node, children: remove ? children.filter((child) => child.attributes?.personId !== childId) : children.some((child) => child.attributes?.personId === childId) ? children : [...children, { name: childName, attributes: { personId: childId, gender: '' } }] };
  }
  return { ...node, children: node.children ? updateTreeRelationship(node.children, parentId, childId, childName, remove) : undefined };
});

const getGenderRole = (gender?: string) => {
  if (gender === 'Male') return 'Father';
  if (gender === 'Female') return 'Mother';
  return 'Parent';
};

const getDescendantRoleLabel = (gender?: string) => {
  if (gender === 'Female') return 'Daughter';
  if (gender === 'Male') return 'Son';
  return 'Child';
};

const buildPersonDisplayLabel = (personName: string, gender?: string, role?: string, isRoot = false, relationshipType?: string | number, depth = 0) => {
  const sanitizedName = personName.trim() || 'Unnamed person';
  if (isRoot) return `Self: ${sanitizedName}`;

  const roleLabel = role === 'spouse'
    ? 'Spouse'
    : role === 'sibling'
      ? ''
    : role === 'ancestor'
      ? getAncestorRoleLabel(gender, depth, false, relationshipType)
      : role === 'child'
        ? 'Child'
        : gender === 'Female'
          ? 'Daughter'
          : gender === 'Male'
            ? 'Son'
            : 'Child';

  if (['Brother', 'Sister', 'Sibling', 'Grandson', 'Granddaughter', 'Grandchild'].includes(roleLabel)) {
    return sanitizedName;
  }

  if (role === 'sibling') {
    return sanitizedName;
  }

  return `${roleLabel}: ${sanitizedName}`;
};

const normalizeRelationshipType = (value?: string | number) => {
  if (value === undefined || value === null) return '';
  return String(value).trim().toLowerCase();
};

const getAncestorRoleLabel = (gender?: string, depth = 0, isRoot = false, relationshipType?: string | number) => {
  if (isRoot) return 'Self';

  const normalizedType = normalizeRelationshipType(relationshipType);
  if (normalizedType.includes('father')) return 'Father';
  if (normalizedType.includes('mother')) return 'Mother';
  if (normalizedType.includes('parent')) return 'Parent';
  if (normalizedType.includes('grandfather') || normalizedType.includes('grand father')) return 'Father';
  if (normalizedType.includes('grandmother') || normalizedType.includes('grand mother')) return 'Mother';

  if (depth >= 1) return gender === 'Female' ? 'Mother' : gender === 'Male' ? 'Father' : 'Parent';
  return gender === 'Female' ? 'Mother' : gender === 'Male' ? 'Father' : 'Parent';
};

const getDisplayRelationshipLabel = (gender?: string, depth = 0, isRoot = false, relationshipType?: string | number) => {
  if (isRoot) return 'Self';
  return getAncestorRoleLabel(gender, depth, false, relationshipType);
};

const getGenerationRoleLabel = (generation: number, gender?: string) => {
  if (generation === 1) return gender === 'Female' ? 'Mother' : gender === 'Male' ? 'Father' : 'Parent';
  if (generation === 2) return gender === 'Female' ? 'Grandmother' : gender === 'Male' ? 'Grandfather' : 'Grandparent';
  if (generation >= 3) return gender === 'Female' ? 'Great Grandmother' : gender === 'Male' ? 'Great Grandfather' : 'Great Grandparent';
  return gender === 'Female' ? 'Mother' : gender === 'Male' ? 'Father' : 'Parent';
};

const getGenerationDisplayText = (generation: number, persons: PersonOption[]) => [...persons]
  .sort((a, b) => {
    const genderOrder = (person: PersonOption) => person.gender === 2 ? 0 : person.gender === 1 ? 1 : 2;
    return genderOrder(a) - genderOrder(b) || (a.displayName || `${a.firstName} ${a.lastName}`.trim()).localeCompare(b.displayName || `${b.firstName} ${b.lastName}`.trim());
  })
  .map((person) => {
    const displayName = person.displayName || `${person.firstName} ${person.lastName}`.trim();
    const label = getGenerationRoleLabel(generation, person.gender === 2 ? 'Female' : person.gender === 1 ? 'Male' : undefined);
    return `${label}: ${displayName}`;
  })
  .join(' + ');

const compactPersonName = (name: string) => {
  const trimmed = name.trim();
  if (!trimmed) return 'Unnamed person';
  const withoutRole = trimmed.replace(/^(Father|Mother|Parent|Daughter|Son|Child|Spouse|Self)\s*:\s*/, '');
  if (withoutRole.length <= 18) return withoutRole;
  return `${withoutRole.slice(0, 15).trimEnd()}…`;
};

const getInitials = (name: string) => {
  const trimmed = name.trim();
  if (!trimmed) return 'NA';

  const parts = trimmed.split(/\s+/).filter(Boolean).slice(0, 2);
  const initials = parts.map((part) => part[0]?.toUpperCase() ?? '').join('');
  return initials || 'NA';
};

const getPersonAge = (dateOfBirth?: string) => {
  if (!dateOfBirth) return 'N/A';

  const birthDate = new Date(dateOfBirth);
  if (Number.isNaN(birthDate.getTime())) return 'N/A';

  const today = new Date();
  let age = today.getFullYear() - birthDate.getFullYear();
  const monthDiff = today.getMonth() - birthDate.getMonth();

  if (monthDiff < 0 || (monthDiff === 0 && today.getDate() < birthDate.getDate())) {
    age -= 1;
  }

  return `${age} years`;
};

const formatPersonTooltip = (name: string, phone?: string, dateOfBirth?: string, currentLocation?: string) => {
  const safeName = name?.trim() || 'Unnamed person';
  const safePhone = phone?.trim() || 'N/A';
  const safeAge = getPersonAge(dateOfBirth);
  const safeLocation = currentLocation?.trim() || 'N/A';

  return (
    <Box sx={{ fontFamily: 'Arial, sans-serif', lineHeight: 1.5, minWidth: 180 }}>
      <Box sx={{ fontWeight: 700, mb: 0.75 }}>{safeName}</Box>
      <Box><Box component="span" sx={{ fontWeight: 700 }}>Mobile No:</Box> {safePhone}</Box>
      <Box><Box component="span" sx={{ fontWeight: 700 }}>Age:</Box> {safeAge}</Box>
      <Box><Box component="span" sx={{ fontWeight: 700 }}>Current Location:</Box> {safeLocation}</Box>
    </Box>
  );
};

const pruneToSelectedBranch = (nodes: TreeNode[], selectedPersonId?: string): TreeNode[] => {
  if (!selectedPersonId) return nodes;

  const keepPath = (node: TreeNode): TreeNode | null => {
    const matchesSelected = node.attributes?.personId === selectedPersonId;
    const keptChildren = (node.children ?? [])
      .map((child) => keepPath(child))
      .filter((child): child is TreeNode => Boolean(child));

    if (matchesSelected) {
      return {
        ...node,
        children: keptChildren.length > 0 ? keptChildren.slice(0, 2) : undefined
      };
    }

    if (keptChildren.length === 0) {
      return null;
    }

    return {
      ...node,
      children: keptChildren.slice(0, 2)
    };
  };

  const pruned = nodes
    .map((node) => keepPath(node))
    .filter((node): node is TreeNode => Boolean(node));

  return pruned.length > 0 ? pruned : nodes;
};

const buildVisibleTree = (nodes: TreeNode[], expandedBranchIds: Record<string, boolean>): TreeNode[] => {
  const visit = (node: TreeNode): TreeNode => {
    const personId = node.attributes?.personId ?? node.name;
    const allChildren = node.children ?? [];
    const isExpanded = Boolean(expandedBranchIds[personId]);
    const visibleChildren = isExpanded ? allChildren : allChildren.slice(0, 2);
    const hiddenChildrenCount = Math.max(allChildren.length - visibleChildren.length, 0);

    return {
      ...node,
      hiddenChildrenCount,
      children: visibleChildren.length > 0 ? visibleChildren.map((child) => visit(child)) : undefined
    };
  };

  return nodes.map((node) => visit(node));
};

const normalizeTreeDisplay = (
  nodes: TreeNode[],
  options: { collapseSiblings: boolean; showOnlyDirectRelations: boolean },
  selectedPersonId?: string,
  view: TreeView = 'full'
): TreeNode[] => {
  const collapsedNodes = view === 'full' ? nodes : pruneToSelectedBranch(nodes, selectedPersonId);

  const collapseNodeChildren = (node: TreeNode): TreeNode => {
    let children = node.children ?? [];
    if (options.collapseSiblings && children.length > 0) {
      const uniqueChildren = Array.from(new Map(children.map((child) => [child.attributes?.personId ?? child.name, child])).values());
      children = uniqueChildren;
    }

    if (options.showOnlyDirectRelations && children.length > 0) {
      const isFocusedPerson = node.attributes?.personId === selectedPersonId;
      children = (isFocusedPerson ? children : children.slice(0, 2)).map((child) => ({ ...child, children: [] }));
    }

    return {
      ...node,
      children: children.length > 0 ? children.map((child) => collapseNodeChildren(child)) : undefined
    };
  };

  return collapsedNodes.map((node) => collapseNodeChildren(node));
};

const getAncestorSummaryText = (generations: AncestorGeneration[]) => [...generations]
  .sort((a, b) => {
    const displayGeneration = (generation: number) => generation === 1 ? 1 : generation === 2 ? 0 : generation;
    return displayGeneration(a.generation) - displayGeneration(b.generation);
  })
  .map((generation) => {
    const displayGeneration = generation.generation === 1 ? 1 : generation.generation === 2 ? 0 : generation.generation;
    const orderedPeople = [...generation.persons].sort((a, b) => {
      const genderOrder = (person: PersonOption) => person.gender === 2 ? 0 : person.gender === 1 ? 1 : 2;
      return genderOrder(a) - genderOrder(b) || (a.displayName || `${a.firstName} ${a.lastName}`.trim()).localeCompare(b.displayName || `${b.firstName} ${b.lastName}`.trim());
    });

    const renderedPeople = orderedPeople.map((person) => {
      const displayName = person.displayName || `${person.firstName} ${person.lastName}`.trim();
      const label = getGenerationRoleLabel(generation.generation, person.gender === 2 ? 'Female' : person.gender === 1 ? 'Male' : undefined);
      return `${label}: ${displayName}`;
    });

    return `Gen ${displayGeneration}: ${renderedPeople.join(' + ')}`;
  })
  .join('\n\n');

const buildParentMap = (tree: TreeNode[]) => {
  const parentMap = new Map<string, Set<string>>();
  const visit = (node: TreeNode, parentId?: string) => {
    const nodeId = node.attributes?.personId ?? `tree-${parentMap.size}`;
    if (parentId) {
      const parents = parentMap.get(nodeId) ?? new Set<string>();
      parents.add(parentId);
      parentMap.set(nodeId, parents);
    }
    node.children?.forEach((child) => visit(child, nodeId));
  };

  tree.forEach((root) => visit(root));
  return parentMap;
};

export const buildGraph = (
  tree: TreeNode[],
  relationships: TreeRelationship[],
  rootPersonId?: string,
  view: TreeView = 'full',
  options: { compactLabels: boolean; onToggleBranch?: (personId: string) => void; orientation?: 'horizontal' | 'vertical' } = { compactLabels: true }
) => {
  const people = new Map<string, TreeNode>();
  const hierarchyEdges: Edge[] = [];
  const parentMap = buildParentMap(tree);
  const nodeDepths = new Map<string, number>();
  const isSpouseRelationship = (relationship: TreeRelationship) => {
    const relationshipType = normalizeRelationshipType(relationship.relationshipType);
    return relationshipType === '7'
      || relationshipType === '8'
      || relationshipType === '16'
      || relationshipType === '17'
      || relationshipType.includes('spouse')
      || relationshipType.includes('husband')
      || relationshipType.includes('wife')
      || relationshipType.includes('partner');
  };
  const structuralRelationships = relationships.filter((relationship) => {
    const relationshipType = normalizeRelationshipType(relationship.relationshipType);
    return relationshipType === '1'
      || relationshipType === '2'
      || relationshipType === '3'
      || relationshipType === '4'
      || relationshipType === '14'
      || relationshipType === '15'
      || relationshipType === '16'
      || relationshipType === '20'
      || relationshipType === '21'
      || relationshipType === '22'
      || relationshipType === '23'
      || relationshipType === '24'
      || relationshipType === '31'
      || relationshipType === '32'
      || isSpouseRelationship(relationship)
      || relationshipType.includes('parent')
      || relationshipType.includes('father')
      || relationshipType.includes('mother')
      || relationshipType.includes('child')
      || relationshipType.includes('son')
      || relationshipType.includes('daughter')
      || relationshipType.includes('adopted')
      || relationshipType.includes('step')
      || relationshipType.includes('biological')
      || relationshipType.includes('foster')
      || relationshipType.includes('spouse')
      || relationshipType.includes('husband')
      || relationshipType.includes('wife')
      || relationshipType.includes('partner');
  });

  const visit = (node: TreeNode, parentId?: string, depth = 0) => {
    const nodeId = node.attributes?.personId ?? `tree-${people.size}`;
    people.set(nodeId, node);
    nodeDepths.set(nodeId, depth);
    if (parentId) {
      hierarchyEdges.push({ id: `hierarchy-${parentId}-${nodeId}`, source: parentId, target: nodeId });
    }
    node.children?.forEach((child) => visit(child, nodeId, depth + 1));
  };
  tree.forEach((root) => visit(root));

  const marriageEdges = structuralRelationships
    .filter(isSpouseRelationship)
    .map((relationship) => ({
      id: relationship.id,
      source: relationship.personId,
      target: relationship.relatedPersonId,
      label: 'Married',
      type: 'smoothstep',
      animated: true,
      labelBgStyle: { fill: '#fff4d6', color: '#604d1b' },
      labelStyle: { fill: '#604d1b', fontWeight: 700, fontSize: 10 },
      style: { stroke: '#b28d3a', strokeWidth: 2.5, strokeDasharray: '5 6' }
    }));
  const explicitEdges = [...hierarchyEdges, ...marriageEdges];

  const uniqueEdges = Array.from(new Map(explicitEdges.map((edge) => [`${edge.source}-${edge.target}`, edge])).values())
    .filter((edge) => people.has(edge.source) && people.has(edge.target));
  const graph = new dagre.graphlib.Graph().setDefaultEdgeLabel(() => ({}));
  const orientation = options.orientation ?? 'horizontal';
  graph.setGraph({ rankdir: orientation === 'horizontal' ? 'LR' : 'TB', nodesep: orientation === 'horizontal' ? 44 : 34, ranksep: orientation === 'horizontal' ? 112 : 76, marginx: 36, marginy: 36, acyclicer: 'greedy' });
  people.forEach((person, id) => graph.setNode(id, { width: options.compactLabels ? 132 : 156, height: options.compactLabels ? 76 : 92 }));
  uniqueEdges.forEach((edge) => graph.setEdge(edge.source, edge.target));
  dagre.layout(graph);

  const parentIds = new Set(Array.from(parentMap.entries()).flatMap(([_, parents]) => [...parents]));
  const spouseIds = new Set(structuralRelationships.filter(isSpouseRelationship).flatMap((relationship) => [relationship.personId, relationship.relatedPersonId]));
  const isFocusedAncestorTree = view === 'ancestors' && tree.length === 1 && !!rootPersonId && tree[0]?.attributes?.personId === rootPersonId;
  const isFocusedDescendantTree = view === 'descendants' && tree.length === 1 && !!rootPersonId && tree[0]?.attributes?.personId === rootPersonId;

  const nodes: Node[] = Array.from(people.entries()).map(([id, person]) => {
    const isRoot = rootPersonId ? id === rootPersonId : false;
    const isSelected = rootPersonId ? id === rootPersonId : false;
    const depth = nodeDepths.get(id) ?? 0;
    const isAncestor = view === 'ancestors' && (isFocusedAncestorTree ? depth > 0 : depth > 0 && parentIds.has(id));
    const relationshipType = relationships.find((relationship) => {
      const matchesSource = relationship.personId === rootPersonId && relationship.relatedPersonId === id;
      const matchesTarget = relationship.relatedPersonId === rootPersonId && relationship.personId === id;
      return matchesSource || matchesTarget;
    })?.relationshipType;
    const normalizedRelationshipType = normalizeRelationshipType(relationshipType);
    const isParentLikeNode = Boolean(
      person.children?.length || person.treeRole === 'parent'
      || parentIds.has(id)
      || normalizedRelationshipType.includes('parent')
      || normalizedRelationshipType.includes('father')
      || normalizedRelationshipType.includes('mother')
    );
    const isSpouseNode = spouseIds.has(id) && !isParentLikeNode && !isAncestor;
    const role = isRoot ? 'root' : person.treeRole === 'parent' ? 'ancestor' : person.treeRole === 'spouse' ? 'spouse' : person.treeRole === 'child' ? 'child' : person.treeRole === 'sibling' ? 'sibling' : isAncestor ? 'ancestor' : isParentLikeNode ? 'ancestor' : isSpouseNode ? 'spouse' : 'child';
    const roleLabel = isRoot
      ? 'Self'
      : isAncestor
        ? getAncestorRoleLabel(person.attributes?.gender, depth, false, relationshipType)
        : isParentLikeNode
          ? getAncestorRoleLabel(person.attributes?.gender, depth, false, relationshipType)
          : isSpouseNode
            ? 'Spouse'
            : isFocusedDescendantTree
              ? getDescendantRoleLabel(person.attributes?.gender)
              : undefined;

    const hiddenChildrenCount = Number((person as TreeNode).hiddenChildrenCount ?? 0);

    return {
      id,
      type: 'person',
      position: { x: graph.node(id).x - (options.compactLabels ? 66 : 78), y: graph.node(id).y - (options.compactLabels ? 38 : 46) },
      data: {
        label: buildPersonDisplayLabel(person.name.trim(), person.attributes?.gender, role, isRoot, relationshipType, depth),
        attributes: person.attributes,
        tooltip: formatPersonTooltip(
          person.name.trim(),
          person.attributes?.phone,
          person.attributes?.dateOfBirth,
          person.attributes?.currentLocation
        ),
        role,
        roleLabel,
        depth,
        relationshipType,
        compact: options.compactLabels,
        hiddenChildrenCount,
        onToggleBranch: options.onToggleBranch,
        personId: id,
        selected: isSelected,
        orientation
      }
    };
  });

  return { nodes, edges: uniqueEdges };
};

type RelationshipAction = {
  label: string;
  relationshipType: number;
};

const relationshipActions: RelationshipAction[] = [
  { label: 'Add Father', relationshipType: 1 },
  { label: 'Add Mother', relationshipType: 2 },
  { label: 'Add Spouse', relationshipType: 16 },
  { label: 'Add Child', relationshipType: 14 },
  { label: 'Add Sibling', relationshipType: 5 },
  { label: 'Add Parent', relationshipType: 1 },
  { label: 'Add Family Member', relationshipType: 17 }
];

const GraphPersonNode = ({ data }: NodeProps) => {
  const attributes = data.attributes as PersonAttributes | undefined;
  const isAncestor = data.role === 'ancestor';
  const isRoot = data.role === 'root';
  const isSpouseNode = data.role === 'spouse' || normalizeRelationshipType(data.relationshipType as string | number | undefined).includes('spouse');
  const compact = Boolean(data.compact);
  const nodeDepth = typeof data.depth === 'number' ? data.depth : 0;
  const ancestorRole = getAncestorRoleLabel(attributes?.gender, nodeDepth, false, data.relationshipType as string | number | undefined);
  const title = isRoot
    ? 'Self'
    : isAncestor
      ? ancestorRole
      : isSpouseNode
        ? 'Spouse'
        : data.role === 'sibling'
          ? ''
        : !compact && data.role === 'child'
          ? 'Child'
        : (typeof data.roleLabel === 'string' && data.roleLabel.trim()
          ? data.roleLabel
          : attributes?.gender === 'Female'
            ? 'Daughter'
            : attributes?.gender === 'Male'
              ? 'Son'
              : 'Child');
  const isSelected = Boolean(data.selected);
  const isHorizontal = data.orientation !== 'vertical';
  const targetPosition = isHorizontal ? Position.Left : Position.Top;
  const sourcePosition = isHorizontal ? Position.Right : Position.Bottom;

  const shouldHideRelationshipLabel = ['Brother', 'Sister', 'Sibling', 'Grandson', 'Granddaughter', 'Grandchild', 'Great Grandson', 'Great Granddaughter', 'Great Grandchild'].includes(title);

  const displayLabel = typeof data.label === 'string' && data.label.trim() ? data.label : title;
  const nodeName = displayLabel.replace(/^(Father|Mother|Parent|Daughter|Son|Child|Spouse|Self)\s*:\s*/, '').trim();
  const compactName = compact ? compactPersonName(displayLabel) : nodeName;
  const hiddenChildrenCount = Number(data.hiddenChildrenCount ?? 0);
  const toggleBranch = typeof data.onToggleBranch === 'function' ? (data.onToggleBranch as (personId: string) => void) : undefined;
  const canToggleChildren = hiddenChildrenCount > 0 && typeof toggleBranch === 'function' && typeof data.personId === 'string';

  return (
    <Tooltip
      title={data.tooltip as React.ReactNode}
      componentsProps={{
        tooltip: {
          sx: {
            bgcolor: '#ffffff',
            color: '#17324d',
            border: '1px solid rgba(23, 50, 77, 0.12)',
            boxShadow: '0 8px 18px rgba(15, 23, 42, 0.12)',
            padding: '10px 12px',
            borderRadius: 1.5,
            fontSize: '0.78rem',
            maxWidth: 220,
            '& .MuiTooltip-arrow': { color: '#ffffff' }
          }
        }
      }}
      arrow
    >
      <Box sx={{
        width: compact ? 132 : 156,
        minHeight: compact ? 76 : 92,
        px: compact ? 0.75 : 1,
        py: compact ? 0.75 : 1,
        display: 'flex',
        flexDirection: 'column',
        alignItems: 'center',
        justifyContent: 'center',
        border: '1px solid',
        borderColor: isSelected ? '#1d4ed8' : isRoot ? '#546a7b' : isSpouseNode ? '#c9a54a' : '#d5d9df',
        borderRadius: 2,
        bgcolor: isSelected ? '#e8f0ff' : isRoot ? '#edf5ff' : isSpouseNode ? '#fff9ef' : '#ffffff',
        color: '#17324d',
        textAlign: 'center',
        boxShadow: isSelected ? '0 0 0 2px rgba(29,78,216,0.16), 0 3px 10px rgba(59, 130, 246, 0.12)' : isSpouseNode ? '0 3px 10px rgba(194, 146, 43, 0.14)' : '0 2px 8px rgba(15, 23, 42, 0.06)',
        fontWeight: 600,
        '& .MuiTypography-root': { lineHeight: 1.15 },
        overflow: 'hidden',
        position: 'relative'
      }}>
        <Handle type="target" position={targetPosition} style={{ opacity: 0, pointerEvents: 'none' }} />
        <Handle type="source" position={sourcePosition} style={{ opacity: 0, pointerEvents: 'none' }} />
        <Box sx={{
          width: compact ? 30 : 38,
          height: compact ? 30 : 38,
          mb: compact ? 0.5 : 0.75,
          borderRadius: '50%',
          bgcolor: isSelected ? '#1d4ed8' : isSpouseNode ? '#d4a72c' : isAncestor ? '#0f766e' : '#94a3b8',
          color: '#ffffff',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          fontSize: compact ? '0.68rem' : '0.78rem',
          fontWeight: 800,
          letterSpacing: '0.04em',
          boxShadow: '0 3px 8px rgba(15,23,42,0.14)'
        }}>
          {getInitials(nodeName)}
        </Box>
        {isSpouseNode && (
          <Box sx={{
            position: 'absolute',
            top: 6,
            right: 6,
            width: 14,
            height: 14,
            borderRadius: '50%',
            bgcolor: '#f7d879',
            color: '#5f4d1d',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            fontSize: '0.62rem',
            boxShadow: '0 1px 4px rgba(130, 97, 18, 0.2)'
          }}>
            💍
          </Box>
        )}
        {(!compact || title === 'Daughter' || title === 'Son') && !shouldHideRelationshipLabel && (
          <Typography variant="caption" sx={{ color: isSpouseNode ? '#8a6a1d' : isAncestor ? '#19766f' : isRoot ? '#2d5f8f' : '#9a6a20', fontWeight: 700, textTransform: 'uppercase', letterSpacing: '0.04em', display: 'block', mb: compact ? 0.15 : 0.4, fontSize: compact ? '0.55rem' : undefined }}>{title}</Typography>
        )}
        {isSpouseNode && !compact && (
          <Typography variant="caption" sx={{ color: '#8a6a1d', display: 'block', fontWeight: 700, mb: 0.25 }}>
            Married
          </Typography>
        )}
        <Typography variant={compact ? 'caption' : 'body2'} sx={{ whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis', fontWeight: compact ? 700 : 600, fontSize: compact ? '0.66rem' : '0.75rem', display: 'block', mb: compact ? 0.1 : 0.25 }}>{compactName}</Typography>
        {!compact && attributes?.dateOfBirth && (
          <Typography variant="caption" sx={{ color: '#64748b', display: 'block' }}>
            {new Date(attributes.dateOfBirth).getFullYear()}
          </Typography>
        )}
        {canToggleChildren && (
          <Button
            size="small"
            variant="outlined"
            onClick={(event) => {
              event.stopPropagation();
              if (typeof data.personId === 'string' && toggleBranch) {
                toggleBranch(data.personId);
              }
            }}
            sx={{
              mt: 0.75,
              minWidth: 0,
              px: 0.8,
              py: 0.2,
              borderRadius: 999,
              borderColor: '#cbd5e1',
              color: '#1f2937',
              fontSize: '0.62rem',
              fontWeight: 700,
              lineHeight: 1.2,
              textTransform: 'none'
            }}
          >
            + {hiddenChildrenCount}
          </Button>
        )}
        <Handle type="source" position={Position.Bottom} style={{ opacity: 0, pointerEvents: 'none' }} />
      </Box>
    </Tooltip>
  );
};

const graphNodeTypes = { person: GraphPersonNode };

export default function FamilyTreePage() {
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [selectedFamily, setSelectedFamily] = useState<FamilyOption | null>(null);
  const [treeData, setTreeData] = useState<TreeNode[]>(fallbackTree);
  const [treeRelationships, setTreeRelationships] = useState<TreeRelationship[]>([]);
  const [persons, setPersons] = useState<PersonOption[]>([]);
  const [selectedPerson, setSelectedPerson] = useState<PersonOption | null>(null);
  const [view, setView] = useState<TreeView>('full');
  const [displayMode, setDisplayMode] = useState<FamilyTreeDisplayMode>('horizontal');
  const [generationDepth, setGenerationDepth] = useState(3);
  const [compactLabels, setCompactLabels] = useState(true);
  const [collapseSiblings, setCollapseSiblings] = useState(true);
  const [expandedBranchIds, setExpandedBranchIds] = useState<Record<string, boolean>>({});
  const [showOnlyDirectRelations, setShowOnlyDirectRelations] = useState(true);
  const [ancestorGenerations, setAncestorGenerations] = useState<AncestorGeneration[]>([]);
  const [descendantGenerations, setDescendantGenerations] = useState<AncestorGeneration[]>([]);
  const [reactFlow, setReactFlow] = useState<ReactFlowInstance<any, any> | null>(null);
  const [message, setMessage] = useState('');
  const [contextPersonId, setContextPersonId] = useState('');
  const [contextMenuPosition, setContextMenuPosition] = useState<{ top: number; left: number } | null>(null);
  const [relationshipAction, setRelationshipAction] = useState<RelationshipAction | null>(null);
  const [newPersonFirstName, setNewPersonFirstName] = useState('');
  const [newPersonLastName, setNewPersonLastName] = useState('');
  const [newPersonGender, setNewPersonGender] = useState(3);
  const [secondParentId, setSecondParentId] = useState('');
  const [birthDate, setBirthDate] = useState('');
  const [isAddingRelatedPerson, setIsAddingRelatedPerson] = useState(false);
  const [isEditMode, setIsEditMode] = useState(false);

  const loadFamilies = async () => {
    try {
      const response = await apiClient.get<FamilyOption[]>('/Families', {
        params: { pageNumber: 1, pageSize: 200 }
      });
      setFamilies(response.data);
    } catch {
      setMessage('Unable to load families. Please refresh and try again.');
    }
  };

  const loadTree = async (familyIdOverride?: string) => {
    const activeFamilyId = familyIdOverride ?? selectedFamily?.id;
    if (!activeFamilyId) {
      setTreeData(fallbackTree);
      setTreeRelationships([]);
      setMessage('Please select a family name to load tree data.');
      return;
    }

    if (selectedPerson) {
      try {
        const directRelationshipsResponse = await apiClient.get<Array<{ id: string; personId: string; relatedPersonId: string; relationshipType: string | number; relationshipTypeId?: number }>>(`/Relationships/person/${selectedPerson.id}`);
        const rootNode: TreeNode = {
          name: getDisplayName(selectedPerson),
          attributes: {
            personId: selectedPerson.id,
            gender: selectedPerson.gender === 2 ? 'Female' : selectedPerson.gender === 1 ? 'Male' : ''
          },
          children: []
        };

        const directPeople = persons.filter((person) => directRelationshipsResponse.data.some((relationship) => {
          const relatedPersonId = relationship.personId === selectedPerson.id ? relationship.relatedPersonId : relationship.personId;
          return person.id === relatedPersonId;
        }));

        const relatedPeople = directPeople.map((person) => {
          const directRelationship = directRelationshipsResponse.data.find((relationship) => {
            const relatedPersonId = relationship.personId === selectedPerson.id ? relationship.relatedPersonId : relationship.personId;
            return relatedPersonId === person.id;
          });

          const relationshipType = normalizeRelationshipType(directRelationship?.relationshipType ?? directRelationship?.relationshipTypeId ?? '');
          const isParent = ['1', '2', '14', '20', '21', '23', '25'].includes(relationshipType)
            || relationshipType.includes('father') || relationshipType.includes('mother') || relationshipType.includes('parent') || relationshipType.includes('guardian');
          const isSpouse = ['7', '8', '16', '17'].includes(relationshipType)
            || relationshipType.includes('spouse') || relationshipType.includes('husband') || relationshipType.includes('wife') || relationshipType.includes('partner');
          const isChild = ['3', '4', '15', '22', '24', '31', '32'].includes(relationshipType)
            || relationshipType.includes('child') || relationshipType.includes('son') || relationshipType.includes('daughter') || relationshipType.includes('adopted') || relationshipType.includes('step');
          const isSibling = ['5', '6', '18', '19'].includes(relationshipType)
            || relationshipType.includes('sibling') || relationshipType.includes('brother') || relationshipType.includes('sister');
          return { person, isParent, isSpouse, isChild, isSibling };
        });

        rootNode.children = relatedPeople
          .sort((left, right) => Number(right.isSpouse) - Number(left.isSpouse) || Number(right.isParent) - Number(left.isParent) || Number(right.isChild) - Number(left.isChild))
          .map(({ person, isParent, isSpouse, isChild, isSibling }) => ({
            name: getDisplayName(person),
            attributes: { personId: person.id, gender: person.gender === 2 ? 'Female' : person.gender === 1 ? 'Male' : '' },
            treeRole: isParent ? 'parent' : isSpouse ? 'spouse' : isChild ? 'child' : isSibling ? 'sibling' : undefined,
            children: isChild ? [rootNode] : undefined
          }));

        const directEdges = directRelationshipsResponse.data.map((relationship) => ({
          id: relationship.id,
          personId: relationship.personId,
          relatedPersonId: relationship.relatedPersonId,
          relationshipType: relationship.relationshipType ?? relationship.relationshipTypeId ?? 'Related'
        }));

        setTreeData([rootNode]);
        setTreeRelationships(directEdges);
        setView('full');
        setAncestorGenerations([]);
        setDescendantGenerations([]);
        return;
      } catch {
        // fall through to full family tree if focused direct relationships cannot be loaded
      }
    }

    try {
      const response = await apiClient.get(`/Relationships/family/${activeFamilyId}/tree`);
      const nodes: TreeNode[] = (response.data.nodes ?? []).map((node: TreeNode) => ({
        ...node,
        name: (node.name ?? '').trim() || 'Unnamed person'
      }));
      setTreeData(nodes);
      setTreeRelationships(response.data.relationships ?? []);
      setView('full');
      setAncestorGenerations([]);
      setDescendantGenerations([]);
      setMessage(nodes.length ? '' : 'No family members found. Add members to this family first.');
    } catch {
      setTreeData(fallbackTree);
      setTreeRelationships([]);
      setMessage('Unable to load tree for the selected family.');
    }
  };

  const loadPersons = async (familyId: string) => {
    try {
      const response = await apiClient.get<PersonOption[]>('/Persons', {
        params: { pageNumber: 1, pageSize: 500, familyId }
      });
      setPersons(response.data);
    } catch {
      setPersons([]);
    }
  };

  const limitDepth = (nodes: TreeNode[], depth: number): TreeNode[] => {
    if (depth <= 0) return nodes.map(({ children: _children, ...node }) => node);
    return nodes.map((node) => ({ ...node, children: node.children ? limitDepth(node.children, depth - 1) : undefined }));
  };

  const loadFocusedView = async (nextView: TreeView, requestedDepth = generationDepth) => {
    if (!selectedPerson || !selectedFamily) {
      setMessage('Select a family and person first.');
      return;
    }

    if (nextView === 'full' || nextView === 'family') {
      await loadTree();
      return;
    }

    try {
      let related: PersonOption[] = [];
      let focusedRelationships: TreeRelationship[] = [];
      const directRelationshipsResponse = await apiClient.get<Array<{ id: string; personId: string; relatedPersonId: string; relationshipType: string | number; relationshipTypeId?: number }>>(`/Relationships/person/${selectedPerson.id}`);
      const directRelationshipMap = new Map<string, string | number>();
      for (const relationship of directRelationshipsResponse.data) {
        const relatedPersonId = relationship.personId === selectedPerson.id ? relationship.relatedPersonId : relationship.personId;
        if (!directRelationshipMap.has(relatedPersonId)) {
          directRelationshipMap.set(relatedPersonId, relationship.relationshipType ?? relationship.relationshipTypeId ?? 'Parent');
        }
      }

      if (nextView === 'ancestors') {
        const response = await apiClient.get<AncestorGeneration[]>(`/Persons/${selectedPerson.id}/ancestor-generations`, {
          params: { maxGenerations: requestedDepth }
        });
        const orderedAncestors = [...response.data].sort((a, b) => a.generation - b.generation);
        setAncestorGenerations([...orderedAncestors].sort((a, b) => b.generation - a.generation));
        related = orderedAncestors.flatMap((generation) => generation.persons);
        focusedRelationships = related.map((person) => ({
          id: `ancestor-${person.id}`,
          personId: selectedPerson.id,
          relatedPersonId: person.id,
          relationshipType: directRelationshipMap.get(person.id) ?? 'Parent'
        }));

        const rootNode: TreeNode = {
          name: getDisplayName(selectedPerson),
          attributes: { personId: selectedPerson.id, gender: selectedPerson.gender === 2 ? 'Female' : selectedPerson.gender === 1 ? 'Male' : '' },
          children: []
        };

        [...response.data].sort((a, b) => a.generation - b.generation).forEach((generation, generationIndex) => {
          const generationNodes = generation.persons.map((person) => ({
            name: getDisplayName(person),
            attributes: { personId: person.id, gender: person.gender === 2 ? 'Female' : person.gender === 1 ? 'Male' : '' }
          }));

          if (generationIndex === 0) {
            rootNode.children = generationNodes;
            return;
          }

          const parentBranch = rootNode.children ?? [];
          generationNodes.forEach((node, index) => {
            const parentNode = parentBranch[Math.min(index, parentBranch.length - 1)];
            if (!parentNode) return;
            if (!parentNode.children) parentNode.children = [];
            parentNode.children.push(node);
          });
        });

        setTreeData([rootNode]);
      } else if (nextView === 'descendants') {
        const response = await apiClient.get<AncestorGeneration[]>(`/Persons/${selectedPerson.id}/descendant-generations`, {
          params: { maxGenerations: requestedDepth }
        });
        setDescendantGenerations(response.data);
        related = response.data.flatMap((generation) => generation.persons);
        focusedRelationships = related.map((person) => ({
          id: `descendant-${person.id}`,
          personId: person.id,
          relatedPersonId: selectedPerson.id,
          relationshipType: directRelationshipMap.get(person.id) ?? 'Child'
        }));
        try {
          const spouseResponse = await apiClient.get<PersonOption>(`/Persons/${selectedPerson.id}/spouse`);
          if (spouseResponse.data) {
            related.push(spouseResponse.data);
            focusedRelationships.push({ id: `spouse-${spouseResponse.data.id}`, personId: selectedPerson.id, relatedPersonId: spouseResponse.data.id, relationshipType: directRelationshipMap.get(spouseResponse.data.id) ?? 'Spouse' });
          }
        } catch {
        }

        const rootNode: TreeNode = {
          name: getDisplayName(selectedPerson),
          attributes: { personId: selectedPerson.id, gender: selectedPerson.gender === 2 ? 'Female' : selectedPerson.gender === 1 ? 'Male' : '' },
          children: []
        };

        [...response.data].sort((a, b) => a.generation - b.generation).forEach((generation, generationIndex) => {
          const generationNodes = generation.persons.map((person) => ({
            name: getDisplayName(person),
            attributes: { personId: person.id, gender: person.gender === 2 ? 'Female' : person.gender === 1 ? 'Male' : '' }
          }));

          if (generationIndex === 0) {
            rootNode.children = generationNodes;
            return;
          }

          const parentBranch = rootNode.children ?? [];
          generationNodes.forEach((node, index) => {
            const parentNode = parentBranch[Math.min(index, parentBranch.length - 1)];
            if (!parentNode) return;
            if (!parentNode.children) parentNode.children = [];
            parentNode.children.push(node);
          });
        });

        setTreeData([rootNode]);
      } else if (nextView === 'spouse') {
        const response = await apiClient.get<PersonOption>(`/Persons/${selectedPerson.id}/spouse`);
        related = response.data ? [response.data] : [];
        focusedRelationships = related.map((person) => ({
          id: `spouse-${person.id}`,
          personId: selectedPerson.id,
          relatedPersonId: person.id,
          relationshipType: directRelationshipMap.get(person.id) ?? 'Spouse'
        }));
      } else {
        const endpoint = `/Persons/${selectedPerson.id}/siblings`;
        const response = await apiClient.get<PersonOption[]>(endpoint);
        related = response.data;
      }

      const root: TreeNode = {
        name: getDisplayName(selectedPerson),
        attributes: { personId: selectedPerson.id, gender: selectedPerson.gender === 2 ? 'Female' : selectedPerson.gender === 1 ? 'Male' : '' },
        children: related.map((person) => ({
          name: getDisplayName(person),
          attributes: { personId: person.id, gender: person.gender === 2 ? 'Female' : person.gender === 1 ? 'Male' : '' }
        }))
      };
      setTreeData([root]);
      setTreeRelationships(focusedRelationships);
      setView(nextView);
      if (nextView !== 'ancestors') setAncestorGenerations([]);
      if (nextView !== 'descendants') setDescendantGenerations([]);
      setMessage(related.length ? '' : `No ${nextView} records found.`);
    } catch {
      setMessage(`Unable to load ${nextView} view.`);
    }
  };

  useEffect(() => {
    void loadFamilies();
  }, []);

  useEffect(() => {
    if (!selectedPerson || !selectedFamily || (view !== 'ancestors' && view !== 'descendants')) {
      return;
    }

    void loadFocusedView(view);
  }, [generationDepth, selectedPerson, selectedFamily, view]);

  useEffect(() => {
    if (!selectedPerson || !selectedFamily || view !== 'full') {
      return;
    }

    void loadTree();
  }, [selectedPerson]);

  useEffect(() => {
    if (!selectedFamily) return;
    const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? 'https://localhost:56082/api/v1.0';
    const hubUrl = `${apiBaseUrl.replace(/\/api\/v\d+\.\d+$/, '')}/hubs/notifications`;
    const connection = new HubConnectionBuilder()
      .withUrl(hubUrl, { accessTokenFactory: () => getAccessToken() ?? '' })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('familyEvent', (event: FamilyRealtimeEvent) => {
      const data = event.data;
      const personId = event.entityId ?? data?.personId;
      const displayName = data?.displayName || [data?.firstName, data?.lastName].filter(Boolean).join(' ');
      if (event.eventName === 'PersonCreated' && personId && displayName) {
        setPersons((current) => current.some((person) => person.id === personId) ? current : [...current, { id: personId, firstName: data?.firstName ?? displayName, lastName: data?.lastName ?? '' }]);
      }
      if (event.eventName === 'PersonUpdated' && personId && displayName) {
        setPersons((current) => current.map((person) => person.id === personId ? { ...person, displayName, firstName: data?.firstName ?? person.firstName, lastName: data?.lastName ?? person.lastName } : person));
        setTreeData((current) => updateTreeNode(current, personId, displayName));
      }
      if ((event.eventName === 'RelationshipCreated' || event.eventName === 'RelationshipDeleted') && data?.personId && data.relatedPersonId) {
        const parentId = data.relationshipType === 14 || data.relationshipType === 23 ? data.personId : data.relatedPersonId;
        const childId = parentId === data.personId ? data.relatedPersonId : data.personId;
        setTreeData((current) => updateTreeRelationship(current, parentId, childId, data.relatedPersonName ?? 'New family member', event.eventName === 'RelationshipDeleted'));
      }
    });

    void connection.start().then(() => connection.invoke('JoinFamily', selectedFamily.id)).catch(() => undefined);
    return () => { void connection.stop(); };
  }, [selectedFamily]);

  const toggleBranch = (personId: string) => {
    setExpandedBranchIds((current) => ({
      ...current,
      [personId]: !current[personId]
    }));
  };

  const focusPerson = async (person: PersonOption | null) => {
    setSelectedPerson(person);
    if (person) {
      setCompactLabels(false);
    }
    if (!person || !selectedFamily) {
      return;
    }

    setExpandedBranchIds((current) => ({
      ...current,
      [person.id]: true
    }));

    await new Promise((resolve) => setTimeout(resolve, 0));
    if (!reactFlow) return;

    const node = reactFlow.getNode(person.id);
    if (node) {
      void reactFlow.setCenter(node.position.x + 90, node.position.y + 28, { zoom: 1.1, duration: 500 });
    }
  };

  const visibleTree = useMemo(
    () => {
      const preparedTree = normalizeTreeDisplay(limitDepth(treeData, generationDepth), { collapseSiblings, showOnlyDirectRelations }, selectedPerson?.id, view);
      return buildVisibleTree(preparedTree, expandedBranchIds);
    },
    [treeData, generationDepth, collapseSiblings, showOnlyDirectRelations, selectedPerson?.id, view, expandedBranchIds]
  );
  const graph = useMemo(
    () => buildGraph(visibleTree, treeRelationships, selectedPerson?.id, view, { compactLabels, onToggleBranch: toggleBranch, orientation: displayMode === 'wide' ? 'vertical' : 'horizontal' }),
    [visibleTree, treeRelationships, selectedPerson?.id, view, compactLabels, displayMode]
  );

  const selectedPersonDetails = useMemo(() => {
    if (!selectedPerson) {
      return null;
    }

    const directRelationships = treeRelationships.filter((relationship) => relationship.personId === selectedPerson.id || relationship.relatedPersonId === selectedPerson.id);
    const spouseName = directRelationships.find((relationship) => {
      const typeText = normalizeRelationshipType(relationship.relationshipType);
      const relatedPersonId = relationship.personId === selectedPerson.id ? relationship.relatedPersonId : relationship.personId;
      const relatedPerson = persons.find((person) => person.id === relatedPersonId);
      const isSpouse = typeText.includes('spouse') || typeText.includes('husband') || typeText.includes('wife') || typeText.includes('partner');
      return isSpouse && relatedPerson;
    });

    const spouse = spouseName ? persons.find((person) => person.id === (spouseName.personId === selectedPerson.id ? spouseName.relatedPersonId : spouseName.personId)) : null;
    const childrenCount = directRelationships.filter((relationship) => {
      const typeText = normalizeRelationshipType(relationship.relationshipType);
      return typeText.includes('child') || typeText.includes('son') || typeText.includes('daughter') || typeText.includes('adopted') || typeText.includes('step');
    }).length;

    return {
      spouseName: spouse ? getDisplayName(spouse) : 'Not listed',
      birthFamily: selectedFamily?.familyName ?? 'Family',
      childrenCount,
      displayName: getDisplayName(selectedPerson)
    };
  }, [selectedPerson, treeRelationships, persons, selectedFamily]);

  const centerSelectedPerson = () => {
    if (!selectedPerson || !reactFlow) {
      return;
    }
    const node = reactFlow.getNode(selectedPerson.id);
    if (node) void reactFlow.setCenter(node.position.x + 95, node.position.y + 29, { zoom: 1.1, duration: 500 });
  };

  const fitTree = () => {
    void reactFlow?.fitView({ padding: 0.2, duration: 500 });
  };

  const expandAllBranches = () => {
    setExpandedBranchIds(Object.fromEntries(
      graph.nodes
        .filter((node) => Number(node.data.hiddenChildrenCount ?? 0) > 0)
        .map((node) => [node.id, true])
    ));
  };

  const collapseAllBranches = () => {
    setExpandedBranchIds({});
  };

  const openRelationshipMenu = (event: MouseEvent, personId?: string) => {
    if (!personId || !selectedFamily) return;
    setContextPersonId(personId);
    setContextMenuPosition({ top: event.clientY, left: event.clientX });
  };

  const closeRelationshipMenu = () => setContextMenuPosition(null);

  const openRelationshipDialog = (action: RelationshipAction) => {
    closeRelationshipMenu();
    setRelationshipAction(action);
    setNewPersonFirstName('');
    setNewPersonLastName('');
    setNewPersonGender(3);
    setSecondParentId('');
    setBirthDate('');
  };

  const closeRelationshipDialog = () => {
    if (!isAddingRelatedPerson) setRelationshipAction(null);
  };

  const addRelatedPerson = async () => {
    if (!selectedFamily || !contextPersonId || !relationshipAction || !newPersonFirstName.trim() || !newPersonLastName.trim()) {
      setMessage('Enter the new person\'s first and last name.');
      return;
    }
    if (relationshipAction.label === 'Add Child' && !secondParentId) {
      setMessage('Select the child\'s second parent.');
      return;
    }

    setIsAddingRelatedPerson(true);
    try {
      if (relationshipAction.label === 'Add Child') {
        await apiClient.post(`/Relationships/person/${contextPersonId}/add-child`, {
          familyId: selectedFamily.id,
          secondParentId,
          firstName: newPersonFirstName.trim(),
          lastName: newPersonLastName.trim(),
          gender: newPersonGender,
          birthDate: birthDate || null
        });
      } else {
        await apiClient.post(`/Relationships/person/${contextPersonId}/add-related`, {
          familyId: selectedFamily.id,
          firstName: newPersonFirstName.trim(),
          lastName: newPersonLastName.trim(),
          gender: newPersonGender,
          relationshipType: relationshipAction.relationshipType
        });
      }
      await loadPersons(selectedFamily.id);
      await loadTree();
      setRelationshipAction(null);
      setMessage(`${relationshipAction.label.replace('Add ', '')} added successfully.`);
    } catch (error: any) {
      setMessage(error?.response?.data?.message ?? error?.response?.data ?? 'Unable to add the related person.');
    } finally {
      setIsAddingRelatedPerson(false);
    }
  };

  return (
    <PageCard title="Family Tree">
      <Stack spacing={2}>
        <Box sx={{ border: '1px solid rgba(15,23,42,0.12)', borderRadius: 2, p: 2, background: 'linear-gradient(180deg, rgba(248,250,252,0.95), rgba(255,255,255,1))', boxShadow: '0 10px 25px rgba(15,23,42,0.03)' }}>
          <Stack spacing={1.5}>
            <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} alignItems="center" justifyContent="space-between">
              <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} alignItems="center" sx={{ flex: 1 }}>
                <Typography variant="h6" sx={{ minWidth: 32 }}>🔍</Typography>
                <Autocomplete
                  options={families}
                  value={selectedFamily}
                  onChange={(_, value) => {
                    setSelectedFamily(value);
                    setSelectedPerson(null);
                    setPersons([]);
                    if (value) {
                      setMessage('');
                      void loadPersons(value.id);
                      void loadTree(value.id);
                    } else {
                      setTreeData(fallbackTree);
                      setTreeRelationships([]);
                    }
                  }}
                  getOptionLabel={(option) => option.familyName}
                  isOptionEqualToValue={(option, value) => option.id === value.id}
                  renderInput={(params) => <TextField {...params} label="Family" size="small" />}
                  sx={{ minWidth: 190 }}
                />
                <Autocomplete
                  options={persons}
                  value={selectedPerson}
                  onChange={(_, value) => {
                    void focusPerson(value);
                  }}
                  getOptionLabel={(option) => option.displayName || `${option.firstName} ${option.lastName}`.trim()}
                  isOptionEqualToValue={(option, value) => option.id === value.id}
                  renderInput={(params) => <TextField {...params} label="Search" size="small" />}
                  disabled={!selectedFamily}
                  sx={{ minWidth: 220, flex: 1 }}
                />
                <TextField
                  select
                  label="Focus"
                  value={selectedPerson?.id ?? ''}
                  onChange={(event) => {
                    const nextPerson = persons.find((person) => person.id === event.target.value);
                    if (nextPerson) void focusPerson(nextPerson);
                  }}
                  size="small"
                  sx={{ minWidth: 220 }}
                >
                  {persons.map((person) => (
                    <MenuItem key={person.id} value={person.id}>{person.displayName || `${person.firstName} ${person.lastName}`.trim()}</MenuItem>
                  ))}
                </TextField>
              </Stack>

              <Button variant={isEditMode ? 'contained' : 'outlined'} onClick={() => setIsEditMode((value) => !value)}>
                {isEditMode ? 'Edit Tree' : 'View Tree'}
              </Button>
            </Stack>

            <Stack direction={{ xs: 'column', md: 'row' }} spacing={1} alignItems="center" justifyContent="space-between">
              <Stack direction="row" spacing={1} flexWrap="wrap">
                <Button variant={view === 'ancestors' ? 'contained' : 'outlined'} size="small" onClick={() => void loadFocusedView('ancestors')}>Ancestors</Button>
                <Button variant={view === 'descendants' ? 'contained' : 'outlined'} size="small" onClick={() => void loadFocusedView('descendants')}>Descendants</Button>
                <Button variant={view === 'full' ? 'contained' : 'outlined'} size="small" onClick={() => void loadFocusedView('full')}>Full Tree</Button>
                <Button variant="outlined" size="small" disabled={!selectedPerson} onClick={() => {
                  const nextDepth = Math.min(generationDepth + 2, 10);
                  setGenerationDepth(nextDepth);
                  void loadFocusedView('ancestors', nextDepth);
                }}>Expand Ancestors</Button>
                <Button variant="outlined" size="small" disabled={!selectedPerson} onClick={() => {
                  const nextDepth = Math.min(generationDepth + 2, 10);
                  setGenerationDepth(nextDepth);
                  void loadFocusedView('descendants', nextDepth);
                }}>Expand Descendants</Button>
              </Stack>

              <Stack direction="row" spacing={1} flexWrap="wrap" justifyContent="flex-end">
                <Button size="small" onClick={() => reactFlow?.zoomOut()}>−</Button>
                <Button size="small">100%</Button>
                <Button size="small" onClick={() => reactFlow?.zoomIn()}>+</Button>
                <Button size="small" onClick={fitTree}>Fit</Button>
                <Button size="small" onClick={centerSelectedPerson}>Center</Button>
                <Button size="small" onClick={expandAllBranches}>Expand All</Button>
                <Button size="small" onClick={collapseAllBranches}>Collapse All</Button>
              </Stack>
            </Stack>

            {isEditMode && (
              <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} flexWrap="wrap">
                {[
                  { label: 'Add Person', relationshipType: 17 },
                  { label: 'Add Parent', relationshipType: 1 },
                  { label: 'Add Child', relationshipType: 14 },
                  { label: 'Add Spouse', relationshipType: 16 },
                  { label: 'Connect Person', relationshipType: 17 }
                ].map((action) => (
                  <Button
                    key={action.label}
                    variant="outlined"
                    color="secondary"
                    size="small"
                    onClick={() => {
                      const dialogAction = relationshipActions.find((item) => item.label === action.label || item.relationshipType === action.relationshipType);
                      if (dialogAction) {
                        openRelationshipDialog(dialogAction);
                      }
                    }}
                  >
                    + {action.label}
                  </Button>
                ))}
              </Stack>
            )}
          </Stack>
        </Box>

        <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
          <Button variant="outlined" onClick={() => void loadTree()}>Reload Tree</Button>
          <Button component={Link} to="/persons" variant="outlined">Add Family Member</Button>
          <TextField select label="Generations" value={generationDepth} onChange={(event) => setGenerationDepth(Number(event.target.value))} sx={{ minWidth: 150 }}>
            <MenuItem value={1}>1 generation</MenuItem>
            <MenuItem value={3}>3 generations</MenuItem>
            <MenuItem value={5}>5 generations</MenuItem>
            <MenuItem value={99}>All generations</MenuItem>
          </TextField>
        </Stack>

        <Stack direction={{ xs: 'column', md: 'row' }} spacing={1} alignItems="center">
          <Button variant="outlined" onClick={centerSelectedPerson}>Center Selected</Button>
          {selectedPerson && selectedFamily && <Button component={Link} to={`/persons?familyId=${selectedFamily.id}&personId=${selectedPerson.id}`} variant="outlined">Open Person Profile</Button>}
          <Button variant={showOnlyDirectRelations ? 'contained' : 'outlined'} onClick={() => setShowOnlyDirectRelations((value) => !value)} size="small">Direct parents/children only</Button>
        </Stack>
        {view === 'ancestors' && ancestorGenerations.length > 0 && (
          <Stack spacing={1} sx={{ borderLeft: '3px solid', borderColor: 'primary.main', pl: 2 }}>
            <Typography variant="subtitle1">Ancestors of {selectedPerson?.displayName || selectedPerson?.firstName}</Typography>
            <Typography variant="body2" sx={{ whiteSpace: 'pre-line' }}>{getAncestorSummaryText(ancestorGenerations)}</Typography>
          </Stack>
        )}
        {view === 'descendants' && descendantGenerations.length > 0 && (
          <Stack spacing={1} sx={{ borderLeft: '3px solid', borderColor: 'secondary.main', pl: 2 }}>
            <Typography variant="subtitle1">Descendants of {selectedPerson?.displayName || selectedPerson?.firstName}</Typography>
            {descendantGenerations.map((generation) => (
              <Typography key={generation.generation} variant="body2">
                <strong>Generation {generation.generation}:</strong>{' '}
                {generation.persons.map((person) => person.displayName || `${person.firstName} ${person.lastName}`).join(', ')}
              </Typography>
            ))}
          </Stack>
        )}
        {message && <Typography color="error">{message}</Typography>}
        <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap" sx={{ px: 0.5 }}>
          <Typography variant="caption" sx={{ color: 'text.secondary', fontWeight: 800, letterSpacing: '.08em', mr: 0.5 }}>VIEW</Typography>
          {([
            { value: 'horizontal', label: 'Horizontal' },
            { value: 'wide', label: 'Wide tree' },
            { value: 'radial', label: 'Radial' },
            { value: 'generations', label: 'Generations' },
            { value: 'list', label: 'List' }
          ] as Array<{ value: FamilyTreeDisplayMode; label: string }>).map((item) => (
            <Button key={item.value} size="small" variant={displayMode === item.value ? 'contained' : 'outlined'} onClick={() => setDisplayMode(item.value)} sx={{ borderRadius: 999, textTransform: 'none' }}>
              {item.label}
            </Button>
          ))}
        </Stack>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems={{ sm: 'center' }} sx={{ px: 0.5 }}>
          <Typography variant="caption" sx={{ fontWeight: 800, color: 'text.secondary', textTransform: 'uppercase', letterSpacing: '0.08em' }}>Legend</Typography>
          <Stack direction="row" spacing={1} flexWrap="wrap">
            {[
              { label: 'Selected', color: '#2563eb' },
              { label: 'Ancestor', color: '#0f766e' },
              { label: 'Spouse', color: '#d4a72c' },
              { label: 'Member', color: '#94a3b8' }
            ].map((item) => (
              <Stack key={item.label} direction="row" spacing={0.5} alignItems="center">
                <Box sx={{ width: 10, height: 10, borderRadius: '50%', bgcolor: item.color }} />
                <Typography variant="caption" color="text.secondary">{item.label}</Typography>
              </Stack>
            ))}
          </Stack>
        </Stack>
        <Stack direction={{ xs: 'column', lg: 'row' }} spacing={2} alignItems="stretch">
          {displayMode === 'horizontal' || displayMode === 'wide' ? (
          <Box sx={{ flex: 1, width: '100%', minWidth: 0, height: { xs: 480, md: 600 }, border: '1px solid rgba(4,93,86,0.20)', borderRadius: 3, overflow: 'hidden', bgcolor: '#f8fafc', position: 'relative' }}>
            <ReactFlow
              nodes={graph.nodes}
              edges={graph.edges}
              nodeTypes={graphNodeTypes}
              onInit={setReactFlow}
              fitView
              onNodeClick={(_, node) => {
                const person = persons.find((option) => option.id === node.id);
                if (person) void focusPerson(person);
              }}
              onNodeContextMenu={(event, node) => {
                event.preventDefault();
                openRelationshipMenu(event, node.id);
              }}
              minZoom={0.25}
              maxZoom={2}
              defaultEdgeOptions={{ type: 'smoothstep', style: { stroke: '#94a3b8', strokeWidth: 1.5 } }}
            >
              <Background gap={18} size={1} color="#cbd5e1" />
              <Controls position="bottom-right" showInteractive={false} />
              <MiniMap pannable zoomable nodeColor={(node) => {
                const data = node.data as { selected?: boolean; role?: string } | undefined;
                if (data?.selected) return '#2563eb';
                if (data?.role === 'spouse') return '#d4a72c';
                if (data?.role === 'ancestor') return '#0f766e';
                return '#94a3b8';
              }} style={{ width: 120, height: 78, borderRadius: 8, border: '1px solid #dbe3ea' }} />
            </ReactFlow>
          </Box>
          ) : (
            <Box sx={{ flex: 1, minWidth: 0, border: '1px solid #e2e9e2', borderRadius: 3, overflow: 'hidden' }}>
              <FamilyTreeAlternativeViews
                mode={displayMode}
                nodes={graph.nodes}
                selectedPersonId={selectedPerson?.id}
                onSelect={(personId) => {
                  const person = persons.find((option) => option.id === personId);
                  if (person) void focusPerson(person);
                }}
              />
            </Box>
          )}

          {selectedPerson && selectedPersonDetails && (
            <Box sx={{ width: { xs: '100%', lg: 320 }, border: '1px solid rgba(15,23,42,0.12)', borderRadius: 2, p: 2, background: 'linear-gradient(180deg, #ffffff 0%, #f8fafc 100%)', boxShadow: '0 10px 20px rgba(15,23,42,0.04)' }}>
              <Stack spacing={2} alignItems="center">
                <Typography variant="h6" sx={{ fontWeight: 700 }}>PERSON PANEL</Typography>
                <Box sx={{ width: 94, height: 94, borderRadius: 2, background: 'linear-gradient(135deg, #dbeafe, #f1f5f9)', border: '1px solid rgba(15,23,42,0.08)', display: 'flex', alignItems: 'center', justifyContent: 'center', fontWeight: 700, color: '#1f2937', fontSize: '1.25rem' }}>
                  {getInitials(selectedPersonDetails.displayName)}
                </Box>

                <Typography variant="h6" sx={{ fontWeight: 700, textAlign: 'center' }}>{selectedPersonDetails.displayName}</Typography>
                <Stack spacing={1} sx={{ width: '100%' }}>
                  <Box>
                    <Typography variant="caption" sx={{ fontWeight: 700, color: 'text.secondary', display: 'block' }}>Birth Family</Typography>
                    <Typography variant="body2">{selectedPersonDetails.birthFamily}</Typography>
                  </Box>
                  <Box>
                    <Typography variant="caption" sx={{ fontWeight: 700, color: 'text.secondary', display: 'block' }}>Spouse</Typography>
                    <Typography variant="body2">{selectedPersonDetails.spouseName}</Typography>
                  </Box>
                  <Box>
                    <Typography variant="caption" sx={{ fontWeight: 700, color: 'text.secondary', display: 'block' }}>Children</Typography>
                    <Typography variant="body2">{selectedPersonDetails.childrenCount}</Typography>
                  </Box>
                </Stack>

                <Stack direction="row" spacing={1} sx={{ width: '100%' }}>
                  <Button component={Link} to={`/persons?familyId=${selectedFamily?.id ?? ''}&personId=${selectedPerson.id}`} variant="contained" size="small" fullWidth>Edit</Button>
                  <Button component={Link} to={`/relationships?personId=${selectedPerson.id}`} variant="outlined" size="small" fullWidth>Relationships</Button>
                </Stack>
                <Button component={Link} to={`/timeline?familyId=${selectedFamily?.id ?? ''}&personId=${selectedPerson.id}`} variant="outlined" size="small" fullWidth>Timeline</Button>
              </Stack>
            </Box>
          )}
        </Stack>
      </Stack>
      <Menu
        open={Boolean(contextMenuPosition)}
        onClose={closeRelationshipMenu}
        anchorReference="anchorPosition"
        anchorPosition={contextMenuPosition ? { top: contextMenuPosition.top, left: contextMenuPosition.left } : undefined}
      >
        {relationshipActions.map((action) => <MenuItem key={action.label} onClick={() => openRelationshipDialog(action)}>{action.label}</MenuItem>)}
      </Menu>
      <Dialog open={Boolean(relationshipAction)} onClose={closeRelationshipDialog} fullWidth maxWidth="xs">
        <DialogTitle>{relationshipAction?.label}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <TextField label="First name" value={newPersonFirstName} onChange={(event) => setNewPersonFirstName(event.target.value)} autoFocus fullWidth />
            <TextField label="Last name" value={newPersonLastName} onChange={(event) => setNewPersonLastName(event.target.value)} fullWidth />
            <TextField select label="Gender" value={newPersonGender} onChange={(event) => setNewPersonGender(Number(event.target.value))} fullWidth>
              <MenuItem value={1}>Male</MenuItem>
              <MenuItem value={2}>Female</MenuItem>
              <MenuItem value={3}>Other</MenuItem>
            </TextField>
            {relationshipAction?.label === 'Add Child' && (
              <>
                <TextField select label="Second parent" value={secondParentId} onChange={(event) => setSecondParentId(event.target.value)} fullWidth>
                  <MenuItem value="">Select second parent</MenuItem>
                  {persons.filter((person) => person.id !== contextPersonId).map((person) => (
                    <MenuItem key={person.id} value={person.id}>{person.displayName || `${person.firstName} ${person.lastName}`.trim()}</MenuItem>
                  ))}
                </TextField>
                <TextField type="date" label="Birth date (optional)" value={birthDate} onChange={(event) => setBirthDate(event.target.value)} InputLabelProps={{ shrink: true }} fullWidth />
              </>
            )}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={closeRelationshipDialog} disabled={isAddingRelatedPerson}>Cancel</Button>
          <Button onClick={() => void addRelatedPerson()} variant="contained" disabled={isAddingRelatedPerson}>Create relationship</Button>
        </DialogActions>
      </Dialog>
    </PageCard>
  );
}
