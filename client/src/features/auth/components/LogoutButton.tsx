import { useMutation } from "@tanstack/react-query";
import { logoutAccount } from "../api/authApi";

export interface LogoutButtonProps {
  // Called once the logout request has finished, whatever its outcome, so the visitor always lands on Log in.
  onDone: () => void;
}

export function LogoutButton({ onDone }: LogoutButtonProps) {
  const mutation = useMutation({
    mutationFn: () => logoutAccount(),
    onSettled: () => onDone(),
  });

  return (
    <button
      type="button"
      className="btn btn-quiet"
      onClick={() => mutation.mutate()}
      disabled={mutation.isPending}
    >
      Log out
    </button>
  );
}
