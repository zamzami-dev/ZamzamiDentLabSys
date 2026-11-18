import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { workStages } from '@/data/mock';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, ArrowRight } from 'lucide-react';

export default function WorkStages() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('workStages.title')}</h1>
        <Button><Plus className="w-4 h-4 mr-2" />{t('workStages.newStage')}</Button>
      </div>

      <div className="relative">
        {/* Timeline line */}
        <div className={cn('absolute top-8 bottom-8 w-0.5 bg-border', isRTL ? 'right-8' : 'left-8')} />

        <div className="space-y-6">
          {workStages.map((stage, index) => (
            <Card key={stage.id} className="relative hover:shadow-md transition-shadow">
              <CardContent className="p-5">
                <div className={cn('flex items-center gap-6', isRTL && 'flex-row-reverse')}>
                  {/* Step number circle */}
                  <div
                    className="w-16 h-16 rounded-full flex items-center justify-center flex-shrink-0 shadow-md"
                    style={{ backgroundColor: stage.color }}
                  >
                    <span className="text-white font-bold text-lg">{stage.order}</span>
                  </div>

                  {/* Content */}
                  <div className={cn('flex-1', isRTL ? 'text-right' : '')}>
                    <div className={cn('flex items-center gap-3', isRTL && 'flex-row-reverse')}>
                      <h3 className="text-lg font-semibold">{stage.name}</h3>
                      <Badge variant="outline">{t('workStages.stageName')}</Badge>
                    </div>
                    <p className="text-muted-foreground mt-1">{stage.description}</p>
                  </div>

                  {/* Arrow */}
                  {index < workStages.length - 1 && (
                    <div className={cn('hidden md:flex', isRTL && 'rotate-180')}>
                      <ArrowRight className="w-6 h-6 text-muted-foreground" />
                    </div>
                  )}
                </div>
              </CardContent>
            </Card>
          ))}
        </div>
      </div>
    </div>
  );
}
