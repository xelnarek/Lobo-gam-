import { redirect } from 'next/navigation';
import { LoboApp } from '@/src/components/LoboApp';

export default async function HomePage({ searchParams }: { searchParams: Promise<{ client?: string }> }) {
  const params = await searchParams;
  if (params.client !== 'web') redirect('/unity/');
  return <LoboApp />;
}
