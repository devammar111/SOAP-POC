"use client";
import { Button } from "@/components/ui/button";
export default function ErrorPage({ reset }: { reset: () => void }) {
  return (
    <main className="page">
      <h1>Workspace unavailable</h1>
      <p>Check the frontend, Redis and SOAP service connection.</p>
      <Button onClick={reset}>Try again</Button>
    </main>
  );
}
