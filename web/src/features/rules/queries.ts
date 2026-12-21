import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, read, type Schemas } from '@/api/client'

export type CategoryRule = Schemas['CategoryRuleResponse']
export type CategoryMapping = Schemas['CategoryMappingResponse']

/** The longest piece of text a rule accepts, the same limit as the API. */
export const ruleTextMaxLength = 100

const rulesKey = ['category-rules']
const mappingsKey = ['category-mappings']

export function useRules() {
  return useQuery({
    queryKey: rulesKey,
    queryFn: () => read(api.GET('/api/category-rules')),
  })
}

/**
 * Creates without an id, and updates with one. Either way the rule is applied to the transactions still without a
 * category (D-114), so the lists that show them are read again.
 */
export function useSaveRule(id?: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (body: Schemas['SaveCategoryRuleRequest']) =>
      read(
        id
          ? api.PUT('/api/category-rules/{id}', {
              params: { path: { id } },
              body,
            })
          : api.POST('/api/category-rules', { body }),
      ),
    onSuccess: ({ categorized }) =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: rulesKey }),
        // Only when something changed; "transactions" also covers the review, whose key is under it
        ...(categorized > 0
          ? [['transactions'], ['categories']].map((queryKey) =>
              queryClient.invalidateQueries({ queryKey }),
            )
          : []),
      ]),
  })
}

export function useDeleteRule() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) =>
      api.DELETE('/api/category-rules/{id}', { params: { path: { id } } }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: rulesKey }),
  })
}

/** Sends every rule in the new order and keeps the order the server answers. */
export function useReorderRules() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (ids: string[]) =>
      read(api.PUT('/api/category-rules/order', { body: { ids } })),
    onSuccess: (rules) => queryClient.setQueryData(rulesKey, rules),
  })
}

export function useMappings() {
  return useQuery({
    queryKey: mappingsKey,
    queryFn: () => read(api.GET('/api/category-mappings')),
  })
}

export function useUpdateMapping() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({
      pluggyCategoryId,
      categoryId,
    }: {
      pluggyCategoryId: string
      categoryId: string | null
    }) =>
      read(
        api.PUT('/api/category-mappings/{pluggyCategoryId}', {
          params: { path: { pluggyCategoryId } },
          body: { categoryId },
        }),
      ),
    onSuccess: (saved) => {
      queryClient.setQueryData<CategoryMapping[]>(mappingsKey, (list) =>
        list?.map((item) =>
          item.pluggyCategoryId === saved.pluggyCategoryId ? saved : item,
        ),
      )
      // The children without a choice of their own follow the parent, so the others may have changed too
      return queryClient.invalidateQueries({ queryKey: mappingsKey })
    },
  })
}
