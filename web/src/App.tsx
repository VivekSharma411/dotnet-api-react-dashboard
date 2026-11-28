import { useCallback, useState } from 'react';
import { type Session } from './lib/api';
import { isExpired } from './lib/format';
import { LoginPage } from './components/LoginPage';
import { Dashboard } from './components/Dashboard';

const SESSION_KEY = 'inventory.session';

// sessionStorage: the sign-in lasts for this browser tab only.
function loadSession(): Session | null {
  try {
    const raw = sessionStorage.getItem(SESSION_KEY);
    const session = raw ? (JSON.parse(raw) as Session) : null;
    return session && !isExpired(session.expiresAt) ? session : null;
  } catch {
    return null;
  }
}

export default function App() {
  const [session, setSession] = useState<Session | null>(loadSession);

  const signIn = useCallback((next: Session) => {
    sessionStorage.setItem(SESSION_KEY, JSON.stringify(next));
    setSession(next);
  }, []);

  const signOut = useCallback(() => {
    sessionStorage.removeItem(SESSION_KEY);
    setSession(null);
  }, []);

  return session ? <Dashboard session={session} onSignOut={signOut} /> : <LoginPage onSignIn={signIn} />;
}
