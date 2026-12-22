import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, read, type Schemas } from '@/api/client'

const queryKey = ['categories']

export function useCategories() {
  return useQuery({ queryKey, queryFn: () => read(api.GET('/api/categories')) })
}

export function useFrequentCategories() {
  return useQuery({
    queryKey: [...queryKey, 'frequent'],
    queryFn: () => read(api.GET('/api/categories/frequent')),
  })
}

/** Creates without an id, and updates with one. */
export function useSaveCategory(id?: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: Schemas['CreateCategoryRequest']) => {
      if (id) {
        const { name, icon, color } = body
        await api.PUT('/api/categories/{id}', {
          params: { path: { id } },
          body: { name, icon, color },
        })
      } else {
        await api.POST('/api/categories', { body })
      }
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey }),
  })
}

export function useDeleteCategory() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) =>
      api.DELETE('/api/categories/{id}', { params: { path: { id } } }),
    // Its transactions were left without a category, its rules deleted and its mappings sent to the review (D-115)
    onSuccess: () =>
      Promise.all(
        [
          queryKey,
          ['transactions'],
          ['category-rules'],
          ['category-mappings'],
        ].map((key) => queryClient.invalidateQueries({ queryKey: key })),
      ),
  })
}
