import { useLocation } from "react-router";

export default function RouteMessage() {
  const { state } = useLocation();
  return state?.message ? <p className="notice success" role="status">{state.message}</p> : null;
}
