import { NextResponse } from 'next/server';
import { getPublicScenarioCatalog } from '@/src/lib/scenario-catalog';

export const runtime = 'nodejs';
export async function GET() {
  return NextResponse.json({cases:getPublicScenarioCatalog()}, {headers:{'Cache-Control':'public, max-age=300'}});
}
