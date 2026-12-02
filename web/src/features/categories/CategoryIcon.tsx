import { DynamicIcon, type IconName } from 'lucide-react/dynamic'
import type { ReactNode } from 'react'
import type { Schemas } from '@/api/client'

interface CategoryIconProps {
  category?: Pick<Schemas['CategoryResponse'], 'icon' | 'color'>
  /** Shown when there is no category. */
  children?: ReactNode
}

export function CategoryIcon({ category, children }: CategoryIconProps) {
  return (
    <span
      className="bg-muted text-muted-foreground grid size-9 shrink-0 place-items-center rounded-lg [&_svg]:size-4"
      style={
        category && {
          color: category.color,
          backgroundColor: `color-mix(in srgb, ${category.color} 16%, transparent)`,
        }
      }
    >
      {category ? <DynamicIcon name={category.icon as IconName} /> : children}
    </span>
  )
}
