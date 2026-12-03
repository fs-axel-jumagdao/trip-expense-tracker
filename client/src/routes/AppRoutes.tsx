import { useLocation, useNavigate, Route, Routes } from "react-router-dom";
import { LoginForm } from "../features/auth/components/LoginForm";
import { LogoutButton } from "../features/auth/components/LogoutButton";
import { RegisterForm } from "../features/auth/components/RegisterForm";
import { RequireAuth } from "./RequireAuth";

// Placeholder until F2 builds the trip list.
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
    <main>
      <h1>Log in</h1>
      <LoginForm onSuccess={() => navigate(returnPath, { replace: true })} />
    </main>
  );
}

function RegisterPage() {
  const navigate = useNavigate();

  return (
    <main>
      <h1>Register</h1>
      <RegisterForm onSuccess={() => navigate(TRIP_LIST_PATH, { replace: true })} />
    </main>
  );
}

function TripListPage() {
  const navigate = useNavigate();

  return (
    <main>
      <h1>Trips</h1>
      <LogoutButton onDone={() => navigate("/login", { replace: true })} />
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
        <Route path={TRIP_LIST_PATH} element={<TripListPage />} />
      </Route>
    </Routes>
  );
}
