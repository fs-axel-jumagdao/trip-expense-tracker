import { Outlet, useLocation, useNavigate, Route, Routes } from "react-router-dom";
import "../App.css";
import { LoginForm } from "../features/auth/components/LoginForm";
import { LogoutButton } from "../features/auth/components/LogoutButton";
import { RegisterForm } from "../features/auth/components/RegisterForm";
import { NewTripForm } from "../features/trips/components/NewTripForm";
import { TripList } from "../features/trips/components/TripList";
import { TripPage } from "../features/trips/components/TripPage";
import { RequireAuth } from "./RequireAuth";

const TRIP_LIST_PATH = "/trips";

// Only a path inside this app is accepted as a return destination.
function readReturnPath(state: unknown): string | null {
  if (typeof state !== "object" || state === null || !("from" in state)) {
    return null;
  }
  const from = state.from;
  if (typeof from !== "string" || !from.startsWith("/") || from.startsWith("//")) {
    return null;
  }
  return from;
}

export function LoginPage() {
  const navigate = useNavigate();
  const { state } = useLocation();
  const returnPath = readReturnPath(state) ?? TRIP_LIST_PATH;

  return (
    <main className="auth-page">
      <h1>Log in</h1>
      <LoginForm onSuccess={() => navigate(returnPath, { replace: true })} />
    </main>
  );
}

function RegisterPage() {
  const navigate = useNavigate();

  return (
    <main className="auth-page">
      <h1>Register</h1>
      <RegisterForm onSuccess={() => navigate(TRIP_LIST_PATH, { replace: true })} />
    </main>
  );
}

// Top bar for the signed-in pages. It holds the Log out button, so no page renders its own.
function AppShell() {
  const navigate = useNavigate();

  return (
    <>
      <header className="app-shell">
        <span className="app-name">Trip Expense Tracker</span>
        <LogoutButton onDone={() => navigate("/login", { replace: true })} />
      </header>
      <Outlet />
    </>
  );
}

function TripListPage() {
  return (
    <main className="page">
      <TripList />
    </main>
  );
}

function NewTripPage() {
  const navigate = useNavigate();

  return (
    <main className="page">
      <h1>New trip</h1>
      <NewTripForm
        onSuccess={(trip) => navigate(`/trips/${trip.id}`, { replace: true })}
      />
    </main>
  );
}

// Expects to be rendered inside a router (BrowserRouter is wired in main.tsx).
export function AppRoutes() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />
      <Route element={<RequireAuth />}>
        <Route element={<AppShell />}>
          <Route path={TRIP_LIST_PATH} element={<TripListPage />} />
          <Route path="/trips/new" element={<NewTripPage />} />
          <Route path="/trips/:tripId" element={<TripPage />} />
        </Route>
      </Route>
    </Routes>
  );
}
