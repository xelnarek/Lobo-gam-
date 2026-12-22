'use client';

import { initializeApp, getApps, type FirebaseApp } from 'firebase/app';
import { getAuth, signInAnonymously, type Auth } from 'firebase/auth';
import {
  addDoc,
  arrayUnion,
  collection,
  doc,
  getDoc,
  getDocs,
  getFirestore,
  query,
  runTransaction,
  setDoc,
  updateDoc,
  where,
  writeBatch,
  type Firestore,
} from 'firebase/firestore';
import { generateRoomCode } from './rules';
import type {
  ActionDoc,
  GameSettings,
  PlayerDoc,
  PublicEventDoc,
  RoomDoc,
  PrivateVoteDoc,
  SealedLeakEntry,
} from '@/src/types/game';

const BATCH_DELETE_CHUNK = 200;

const firebaseConfig = {
  apiKey: process.env.NEXT_PUBLIC_FIREBASE_API_KEY,
  authDomain: process.env.NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN,
  projectId: process.env.NEXT_PUBLIC_FIREBASE_PROJECT_ID,
  storageBucket: process.env.NEXT_PUBLIC_FIREBASE_STORAGE_BUCKET,
  messagingSenderId: process.env.NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID,
  appId: process.env.NEXT_PUBLIC_FIREBASE_APP_ID,
};

export function isFirebaseConfigured(): boolean {
  return Boolean(
    firebaseConfig.apiKey &&
      firebaseConfig.authDomain &&
      firebaseConfig.projectId &&
      firebaseConfig.appId
  );
}

let cachedApp: FirebaseApp | null = null;
let cachedAuth: Auth | null = null;
let cachedDb: Firestore | null = null;

export function getFirebaseClients(): { app: FirebaseApp; auth: Auth; db: Firestore } | null {
  if (!isFirebaseConfigured()) return null;
  if (!cachedApp) {
    cachedApp = getApps().length > 0 ? getApps()[0] : initializeApp(firebaseConfig);
    cachedAuth = getAuth(cachedApp);
    cachedDb = getFirestore(cachedApp);
  }
  return { app: cachedApp, auth: cachedAuth!, db: cachedDb! };
}

export async function ensureAnonymousUid(): Promise<string> {
  const clients = getFirebaseClients();
  if (!clients) throw new Error('Firebase nie jest skonfigurowany.');
  if (clients.auth.currentUser) return clients.auth.currentUser.uid;
  const cred = await signInAnonymously(clients.auth);
  return cred.user.uid;
}

export async function getAuthIdToken(): Promise<string | null> {
  const clients = getFirebaseClients();
  if (!clients?.auth.currentUser) return null;
  return clients.auth.currentUser.getIdToken();
}

export async function createRoomInFirestore(
  hostUid: string,
  settings: GameSettings,
  hostPlayer: Omit<PlayerDoc, 'uid' | 'isHost' | 'joinedAt'>
): Promise<string> {
  const clients = getFirebaseClients();
  if (!clients) throw new Error('Firebase nie jest skonfigurowany.');

  let code = '';
  for (let attempt = 0; attempt < 8; attempt++) {
    const candidate = generateRoomCode();
    const roomRef = doc(clients.db, 'rooms', candidate);
    const playerRef = doc(clients.db, 'rooms', candidate, 'players', hostUid);
    const committed = await runTransaction(clients.db, async (transaction) => {
      const existing = await transaction.get(roomRef);
      if (existing.exists()) return false;
      const now = Date.now();
      const roomData: RoomDoc = {
        code: candidate, gameId: '', hostUid, phase: 'lobby', round: 1,
        roundEndsAt: null, pausedRemainingMs: null, settings, caseId: null,
        caseTitle: '', spark: '', narration: '', settingLabel: '', solutionBlob: '',
        suspects: [], evidence: [], duelQuestions: [], twists: [], activeTwist: null,
        hotSeatTargetUid: null, hotSeatQuestion: '', tieBreakerCandidates: [],
        voteRound: 1, tension: settings.intensity * 8, finale: null, fallbackUsed: false,
        createdAt: now, updatedAt: now,
      };
      transaction.set(roomRef, roomData);
      transaction.set(playerRef, { ...hostPlayer, uid: hostUid, isHost: true, joinedAt: now });
      return true;
    });
    if (committed) { code = candidate; break; }
  }
  if (!code) throw new Error('Nie udało się wygenerować wolnego kodu pokoju.');

  const now = Date.now();
  const roomData: RoomDoc = {
    code,
    gameId: '',
    hostUid,
    phase: 'lobby',
    round: 1,
    roundEndsAt: null,
    pausedRemainingMs: null,
    settings,
    caseId: null,
    caseTitle: '',
    spark: '',
    narration: '',
    settingLabel: '',
    solutionBlob: '',
    suspects: [],
    evidence: [],
    duelQuestions: [],
    twists: [],
    activeTwist: null,
    hotSeatTargetUid: null,
    hotSeatQuestion: '',
    tieBreakerCandidates: [],
    voteRound: 1,
    tension: settings.intensity * 8,
    finale: null,
    fallbackUsed: false,
    createdAt: now,
    updatedAt: now,
  };

  await setDoc(doc(clients.db, 'rooms', code), roomData);
  await setDoc(doc(clients.db, 'rooms', code, 'players', hostUid), {
    ...hostPlayer,
    uid: hostUid,
    isHost: true,
    joinedAt: now,
  });
  return code;
}

export async function joinRoomInFirestore(
  code: string,
  uid: string,
  player: Omit<PlayerDoc, 'uid' | 'isHost' | 'isSpectator' | 'joinedAt'>
): Promise<{ isSpectator: boolean }> {
  const clients = getFirebaseClients();
  if (!clients) throw new Error('Firebase nie jest skonfigurowany.');

  const roomSnap = await getDoc(doc(clients.db, 'rooms', code));
  if (!roomSnap.exists()) throw new Error('Nie znaleziono pokoju o tym kodzie.');
  const room = roomSnap.data() as RoomDoc;
  const playerRef = doc(clients.db, 'rooms', code, 'players', uid);
  const existing = await getDoc(playerRef);
  if (existing.exists()) {
    return { isSpectator: Boolean((existing.data() as PlayerDoc).isSpectator) };
  }

  const isSpectator = room.phase !== 'lobby';
  await setDoc(playerRef, {
    ...player,
    uid,
    isHost: false,
    isSpectator,
    joinedAt: Date.now(),
  });
  return { isSpectator };
}

export async function saveSealedSecrets(
  code: string,
  gameId: string,
  sealedSecrets: Record<string, string>
): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients) return;
  const now = Date.now();
  const batch = writeBatch(clients.db);
  for (const [uid, sealedRole] of Object.entries(sealedSecrets)) {
    batch.set(doc(clients.db, 'rooms', code, 'secrets', uid), {
      gameId, sealedRole, sealedLeaks: [], updatedAt: now,
    });
  }
  await batch.commit();
}

export async function savePrivateVote(
  code: string,
  uid: string,
  vote: { targetUid: string; answers: Record<string, number> }
): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients) throw new Error('Firebase nie jest skonfigurowany.');
  await setDoc(doc(clients.db, 'rooms', code, 'votes', uid), {
    targetUid: vote.targetUid, answers: vote.answers, updatedAt: Date.now(),
  });
}

export async function getPrivateVotes(code: string): Promise<Record<string, PrivateVoteDoc>> {
  const clients = getFirebaseClients();
  if (!clients) throw new Error('Firebase nie jest skonfigurowany.');
  const snap = await getDocs(collection(clients.db, 'rooms', code, 'votes'));
  return Object.fromEntries(snap.docs.map((entry) => [entry.id, entry.data() as PrivateVoteDoc]));
}

export async function clearPrivateVotes(code: string): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients) throw new Error('Firebase nie jest skonfigurowany.');
  const snap = await getDocs(collection(clients.db, 'rooms', code, 'votes'));
  for (let i = 0; i < snap.docs.length; i += BATCH_DELETE_CHUNK) {
    const batch = writeBatch(clients.db);
    for (const entry of snap.docs.slice(i, i + BATCH_DELETE_CHUNK)) batch.delete(entry.ref);
    await batch.commit();
  }
}

// Uses arrayUnion so sealedRole is NEVER overwritten when leaks arrive!
export async function appendSealedLeaks(
  code: string,
  leaks: SealedLeakEntry[]
): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients || leaks.length === 0) return;
  const now = Date.now();
  await Promise.all(
    leaks.map((leak) =>
      setDoc(
        doc(clients.db, 'rooms', code, 'secrets', leak.targetUid),
        {
          sealedLeaks: arrayUnion({ id: leak.id, round: leak.round, blob: leak.blob }),
          updatedAt: now,
        },
        { merge: true }
      )
    )
  );
}

export async function postActionDoc(
  code: string,
  action: Omit<ActionDoc, 'id' | 'createdAt' | 'processed'>
): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients) return;
  await addDoc(collection(clients.db, 'rooms', code, 'actions'), {
    ...action,
    processed: false,
    createdAt: Date.now(),
  });
}

// Idempotent host action flush using Firestore transactions
export async function flushPendingActions(code: string): Promise<ActionDoc[]> {
  const clients = getFirebaseClients();
  if (!clients) return [];
  const q = query(
    collection(clients.db, 'rooms', code, 'actions'),
    where('processed', '==', false)
  );
  const snap = await getDocs(q);
  const claimed: ActionDoc[] = [];

  for (const actionDoc of snap.docs) {
    const result = await runTransaction(clients.db, async (tx) => {
      const fresh = await tx.get(actionDoc.ref);
      if (!fresh.exists()) return null;
      const data = fresh.data() as ActionDoc;
      if (data.processed) return null;
      tx.update(actionDoc.ref, { processed: true });
      return { ...data, id: fresh.id, processed: true };
    });
    if (result) claimed.push(result);
  }
  return claimed;
}

export async function postPublicEventDoc(
  code: string,
  event: Omit<PublicEventDoc, 'id' | 'createdAt'>
): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients) return;
  await addDoc(collection(clients.db, 'rooms', code, 'publicEvents'), {
    ...event,
    createdAt: Date.now(),
  });
}

export async function updateRoomFields(code: string, patch: Partial<RoomDoc>): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients) return;
  await updateDoc(doc(clients.db, 'rooms', code), {
    ...patch,
    updatedAt: Date.now(),
  });
}

export async function updatePlayerFields(
  code: string,
  uid: string,
  patch: Partial<PlayerDoc>
): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients) return;
  await updateDoc(doc(clients.db, 'rooms', code, 'players', uid), patch);
}

export async function revealPlayerItem(
  code: string,
  uid: string,
  actorNick: string,
  item: string
): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients) throw new Error('Firebase nie jest skonfigurowany.');

  const playerRef = doc(clients.db, 'rooms', code, 'players', uid);
  const eventRef = doc(collection(clients.db, 'rooms', code, 'publicEvents'));
  const now = Date.now();

  await runTransaction(clients.db, async (transaction) => {
    const playerSnap = await transaction.get(playerRef);
    if (!playerSnap.exists()) throw new Error('Nie znaleziono profilu gracza w tym pokoju.');

    const player = playerSnap.data() as PlayerDoc;
    if (player.isSpectator) throw new Error('Widz nie może ujawniać przedmiotów.');
    if (player.itemUsed) throw new Error('Ten przedmiot został już wykorzystany.');

    transaction.update(playerRef, { itemUsed: true });
    transaction.set(eventRef, {
      actorUid: uid,
      actorNick: actorNick.slice(0, 40),
      kind: 'item_shown',
      text: `ujawnia przedmiot: ${item.slice(0, 180)}`,
      createdAt: now,
    });
  });
}

export async function activatePlayerAbility(
  code: string, uid: string, actorNick: string, ability: string
): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients) throw new Error('Firebase nie jest skonfigurowany.');
  const playerRef = doc(clients.db, 'rooms', code, 'players', uid);
  const eventRef = doc(collection(clients.db, 'rooms', code, 'publicEvents'));
  const now = Date.now();
  await runTransaction(clients.db, async (transaction) => {
    const playerSnap = await transaction.get(playerRef);
    if (!playerSnap.exists()) throw new Error('Nie znaleziono profilu gracza w tym pokoju.');
    const player = playerSnap.data() as PlayerDoc;
    if (player.isSpectator) throw new Error('Widz nie może aktywować zdolności.');
    if (player.abilityUsed) throw new Error('Ta zdolność została już wykorzystana.');
    transaction.update(playerRef, { abilityUsed: true });
    transaction.set(eventRef, {
      actorUid: uid,
      actorNick: actorNick.slice(0, 40),
      kind: 'ability',
      text: 'aktywuje zdolność: ' + ability.slice(0, 160),
      createdAt: now,
    });
  });
}

async function deleteSubcollectionChunked(code: string, sub: string): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients) return;
  const snap = await getDocs(collection(clients.db, 'rooms', code, sub));
  const refs = snap.docs.map((d) => d.ref);
  for (let i = 0; i < refs.length; i += BATCH_DELETE_CHUNK) {
    const batch = writeBatch(clients.db);
    for (const ref of refs.slice(i, i + BATCH_DELETE_CHUNK)) {
      batch.delete(ref);
    }
    await batch.commit();
  }
}

export async function rematchRoom(code: string): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients) return;
  await deleteSubcollectionChunked(code, 'secrets');
  await deleteSubcollectionChunked(code, 'actions');
  await deleteSubcollectionChunked(code, 'publicEvents');
  await deleteSubcollectionChunked(code, 'votes');

  const playersSnap = await getDocs(collection(clients.db, 'rooms', code, 'players'));
  const docs = playersSnap.docs;
  for (let i = 0; i < docs.length; i += BATCH_DELETE_CHUNK) {
    const batch = writeBatch(clients.db);
    for (const pDoc of docs.slice(i, i + BATCH_DELETE_CHUNK)) {
      batch.update(pDoc.ref, {
        isSpectator: false,
        itemUsed: false,
        abilityUsed: false,
      });
    }
    await batch.commit();
  }

  await updateRoomFields(code, {
    gameId: '',
    phase: 'lobby',
    round: 1,
    roundEndsAt: null,
    pausedRemainingMs: null,
    caseId: null,
    caseTitle: '',
    spark: '',
    narration: '',
    settingLabel: '',
    solutionBlob: '',
    suspects: [],
    evidence: [],
    duelQuestions: [],
    twists: [],
    activeTwist: null,
    hotSeatTargetUid: null,
    hotSeatQuestion: '',
    tieBreakerCandidates: [],
    voteRound: 1,
    finale: null,
    fallbackUsed: false,
  });
}

export async function deleteRoomCompletely(code: string): Promise<void> {
  const clients = getFirebaseClients();
  if (!clients) return;
  const subcollections = ['players', 'secrets', 'actions', 'publicEvents', 'votes'];
  for (const sub of subcollections) {
    await deleteSubcollectionChunked(code, sub);
  }
  const batch = writeBatch(clients.db);
  batch.delete(doc(clients.db, 'rooms', code));
  await batch.commit();
}
