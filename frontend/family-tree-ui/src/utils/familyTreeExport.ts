import type { Edge, Node } from '@xyflow/react';

type ExportNode = Node & {
  position: { x: number; y: number };
  data: Record<string, unknown>;
  width?: number;
  height?: number;
  measured?: { width?: number; height?: number };
};

const escapeXml = (value: string) => value
  .replace(/&/g, '&amp;')
  .replace(/</g, '&lt;')
  .replace(/>/g, '&gt;')
  .replace(/"/g, '&quot;')
  .replace(/'/g, '&apos;');

const truncate = (value: string, maxLength: number) =>
  value.length > maxLength ? `${value.slice(0, maxLength - 1)}…` : value;

const getNodeSize = (node: ExportNode) => ({
  width: node.measured?.width ?? node.width ?? (node.data.compact ? 132 : 156),
  height: node.measured?.height ?? node.height ?? (node.data.compact ? 76 : 92)
});

export function buildFamilyTreeSvg(nodes: Node[], edges: Edge[], title: string): string {
  const exportNodes = nodes as ExportNode[];
  if (exportNodes.length === 0) {
    throw new Error('There are no family members to export.');
  }

  const bounds = exportNodes.map((node) => {
    const size = getNodeSize(node);
    return {
      left: node.position.x,
      top: node.position.y,
      right: node.position.x + size.width,
      bottom: node.position.y + size.height
    };
  });
  const padding = 48;
  const headerHeight = 76;
  const minX = Math.min(...bounds.map((item) => item.left));
  const minY = Math.min(...bounds.map((item) => item.top));
  const maxX = Math.max(...bounds.map((item) => item.right));
  const maxY = Math.max(...bounds.map((item) => item.bottom));
  const width = Math.max(480, maxX - minX + padding * 2);
  const height = Math.max(260, maxY - minY + padding * 2 + headerHeight);
  const offsetX = padding - minX;
  const offsetY = padding + headerHeight - minY;
  const byId = new Map<string, ExportNode>(exportNodes.map((node) => [node.id, node] as const));

  const edgeMarkup = edges.map((edge) => {
    const source = byId.get(edge.source);
    const target = byId.get(edge.target);
    if (!source || !target) return '';
    const sourceSize = getNodeSize(source);
    const targetSize = getNodeSize(target);
    const sx = source.position.x + sourceSize.width / 2 + offsetX;
    const sy = source.position.y + sourceSize.height / 2 + offsetY;
    const tx = target.position.x + targetSize.width / 2 + offsetX;
    const ty = target.position.y + targetSize.height / 2 + offsetY;
    const isSpouse = String(edge.label ?? '').toLowerCase().includes('married')
      || String(edge.id).toLowerCase().includes('spouse');
    const path = Math.abs(tx - sx) >= Math.abs(ty - sy)
      ? `M ${sx} ${sy} C ${(sx + tx) / 2} ${sy}, ${(sx + tx) / 2} ${ty}, ${tx} ${ty}`
      : `M ${sx} ${sy} C ${sx} ${(sy + ty) / 2}, ${tx} ${(sy + ty) / 2}, ${tx} ${ty}`;
    return `<path d="${path}" fill="none" stroke="${isSpouse ? '#bd9639' : '#94a3b8'}" stroke-width="${isSpouse ? 2.6 : 1.8}" ${isSpouse ? 'stroke-dasharray="7 6"' : ''} stroke-linecap="round"/>`;
  }).join('');

  const nodeMarkup = exportNodes.map((node) => {
    const size = getNodeSize(node);
    const x = node.position.x + offsetX;
    const y = node.position.y + offsetY;
    const role = String(node.data.roleLabel ?? node.data.role ?? 'Family member');
    const rawLabel = String(node.data.label ?? 'Unnamed person');
    const name = rawLabel.replace(/^(Father|Mother|Parent|Daughter|Son|Child|Spouse|Self)\s*:\s*/, '');
    const isSelected = Boolean(node.data.selected);
    const isSpouse = node.data.role === 'spouse';
    const isAncestor = node.data.role === 'ancestor';
    const border = isSelected ? '#2563eb' : isSpouse ? '#c9a54a' : isAncestor ? '#0f766e' : '#cbd5e1';
    const fill = isSelected ? '#eff6ff' : isSpouse ? '#fffbeb' : '#ffffff';
    const avatar = isSelected ? '#2563eb' : isSpouse ? '#d4a72c' : isAncestor ? '#0f766e' : '#94a3b8';
    const initials = name.split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]?.toUpperCase()).join('') || 'NA';
    const date = (node.data.attributes as { dateOfBirth?: string } | undefined)?.dateOfBirth;
    const year = date ? new Date(date).getFullYear() : null;
    const cardWidth = Math.max(size.width, 132);
    const centerX = x + cardWidth / 2;
    const nameText = truncate(name, size.width <= 132 ? 20 : 26);
    return `<g>
      <rect x="${x}" y="${y}" width="${cardWidth}" height="${size.height}" rx="12" fill="${fill}" stroke="${border}" stroke-width="${isSelected ? 2.4 : 1.5}"/>
      <circle cx="${centerX}" cy="${y + 20}" r="12" fill="${avatar}"/>
      <text x="${centerX}" y="${y + 24}" text-anchor="middle" font-family="Arial,sans-serif" font-size="9" font-weight="700" fill="#fff">${escapeXml(initials)}</text>
      <text x="${centerX}" y="${y + 43}" text-anchor="middle" font-family="Arial,sans-serif" font-size="9" font-weight="700" fill="${isSpouse ? '#8a6a1d' : '#526579'}">${escapeXml(truncate(role, 24).toUpperCase())}</text>
      <text x="${centerX}" y="${y + 59}" text-anchor="middle" font-family="Arial,sans-serif" font-size="10" font-weight="700" fill="#17324d">${escapeXml(nameText)}</text>
      ${year ? `<text x="${centerX}" y="${y + 73}" text-anchor="middle" font-family="Arial,sans-serif" font-size="8" fill="#64748b">${year}</text>` : ''}
    </g>`;
  }).join('');

  return `<?xml version="1.0" encoding="UTF-8"?>
<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}" role="img" aria-labelledby="tree-title">
  <title id="tree-title">${escapeXml(title)}</title>
  <rect width="100%" height="100%" fill="#f8fafc"/>
  <text x="${padding}" y="38" font-family="Arial,sans-serif" font-size="22" font-weight="700" fill="#17324d">${escapeXml(title)}</text>
  <text x="${padding}" y="58" font-family="Arial,sans-serif" font-size="10" fill="#64748b">Family relationship map</text>
  ${edgeMarkup}
  ${nodeMarkup}
</svg>`;
}

const safeFileName = (value: string) =>
  value.trim().toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '') || 'family-tree';

export function downloadFamilyTreeSvg(svg: string, title: string) {
  const blob = new Blob([svg], { type: 'image/svg+xml;charset=utf-8' });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = `${safeFileName(title)}.svg`;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  window.setTimeout(() => URL.revokeObjectURL(url), 1000);
}

export function printFamilyTreePdf(svg: string, title: string) {
  const printWindow = window.open('', '_blank');
  if (!printWindow) {
    throw new Error('The print window was blocked. Allow pop-ups and try again.');
  }

  const escapedTitle = escapeXml(title);
  printWindow.document.open();
  printWindow.document.write(`<!doctype html>
<html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>${escapedTitle}</title>
<style>
  @page { size: landscape; margin: 12mm; }
  * { box-sizing: border-box; }
  html, body { margin: 0; padding: 0; background: #fff; }
  body { font-family: Arial, sans-serif; }
  svg { display: block; width: 100%; height: auto; max-height: 95vh; object-fit: contain; }
  @media screen { body { padding: 20px; } }
  @media print { svg { width: 100%; max-height: none; page-break-inside: avoid; } }
</style></head><body>${svg}
<script>window.addEventListener('load', function () { window.setTimeout(function () { window.print(); }, 250); });</script>
</body></html>`);
  printWindow.document.close();
}
