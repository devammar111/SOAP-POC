import Link from "next/link";
export default function AccessDenied() {
  return (
    <section className="page">
      <h1>Access denied</h1>
      <p>Your current organization role cannot open this page.</p>
      <Link href="/dashboard">Return to dashboard</Link>
    </section>
  );
}
