import { Button } from "@/components/ui/button";
export function Pagination({
  page,
  size,
  total,
  change,
}: {
  page: number;
  size: number;
  total: number;
  change: (page: number) => void;
}) {
  return (
    <div className="pagination">
      <span>
        {total
          ? (page - 1) * size + 1 + "–" + Math.min(page * size, total) + " of " + total
          : "0 records"}
      </span>
      <div>
        <Button variant="outline" disabled={page <= 1} onClick={() => change(page - 1)}>
          Previous
        </Button>
        <Button variant="outline" disabled={page * size >= total} onClick={() => change(page + 1)}>
          Next
        </Button>
      </div>
    </div>
  );
}
