import * as React from "react";
import { badgeVariants } from "./badge-variants";
import type { VariantProps } from "class-variance-authority";
import { cn } from "@/lib/cn";

export interface BadgeProps
  extends React.HTMLAttributes<HTMLSpanElement>,
    VariantProps<typeof badgeVariants> {}

export function Badge({ className, variant, ...props }: BadgeProps) {
  return <span className={cn(badgeVariants({ variant }), className)} {...props} />;
}
