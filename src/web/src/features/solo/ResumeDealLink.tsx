import { Button } from '@/components/ui/button'
import { readSavedDeal } from './savedDeal'
import { useGetGameQuery } from './soloApi'

export function ResumeDealLink({ accountId }: { accountId: string }) {
  const dealId = readSavedDeal(accountId)
  const { currentData: savedDeal, isError } = useGetGameQuery(dealId, {
    skip: !dealId,
    refetchOnMountOrArgChange: true,
  })

  if (isError || savedDeal?.outcome !== 'inProgress') return null
  return <Button asChild><a href="#solo">Resume deal</a></Button>
}
