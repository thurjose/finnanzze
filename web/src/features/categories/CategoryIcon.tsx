import { Tag } from 'lucide-react'
import type { ReactNode } from 'react'
import type { Schemas } from '@/api/client'
import { categoryIcons } from './icons'

interface CategoryIconProps {
  category?: Pick<Schemas['CategoryResponse'], 'icon' | 'color'>
  /** Shown when there is no category. */
  children?: ReactNode
}

export function CategoryIcon({ category, children }: CategoryIconProps) {
  const Icon = category && (categoryIcons[category.icon] ?? Tag)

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
      {Icon ? <Icon /> : children}
    </span>
  )
}
