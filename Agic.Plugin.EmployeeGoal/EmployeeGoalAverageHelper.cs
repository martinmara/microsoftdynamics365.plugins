using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;

namespace Agic.Plugin.EmployeeGoal
{
    public class EmployeeGoalAverageHelper
    {
        public static void RecalculateAverageAndUpdateEmployeePerformance(IOrganizationService service, ITracingService tracingService, EntityReference employeePerformanceRef)
        {
            try
            {
                if (service == null)
                {
                    throw new InvalidPluginExecutionException("Service is null.");
                }
                if (tracingService == null)
                {
                    throw new InvalidPluginExecutionException("TracingService is null.");
                }
                if (employeePerformanceRef == null)
                {
                    tracingService.Trace("EmployeePerformanceRef is null, skip.");
                    return;
                }
                #region Fetch Xml Query
                var fetchXml = $@"
                    <fetch aggregate='true'>
                      <entity name='agic_employeegoal'>
                        <attribute name='agic_weightedscore' alias='sumWeightedScore' aggregate='sum' />
                        <attribute name='agic_weight' alias='sumWeight' aggregate='sum' />
                        <filter>
                          <condition attribute='agic_employeeperformanceid' operator='eq' value='{employeePerformanceRef.Id}' />
                        </filter>
                      </entity>
                    </fetch>";
                #endregion
                EntityCollection result = service.RetrieveMultiple(new FetchExpression(fetchXml));
                if ( result.Entities.Count == 0)
                {
                    tracingService.Trace("Aggregate result is empty.");
                    return;
                }
                Entity row = result.Entities[0];
                AliasedValue weightedScoreValue = row.GetAttributeValue<AliasedValue>("sumWeightedScore");
                AliasedValue weightValue = row.GetAttributeValue<AliasedValue>("sumWeight");

                decimal sumWeightedScore = 0;
                decimal sumWeight = 0;

                if (weightedScoreValue != null && weightedScoreValue.Value != null)
                {
                    sumWeightedScore = (decimal)weightedScoreValue.Value;
                }

                if (weightValue != null && weightValue.Value != null)
                {
                    sumWeight = (decimal)weightValue.Value;
                }

                decimal averageResult = 0;

                if (sumWeight > 0)
                {
                    averageResult = sumWeightedScore / sumWeight;
                }

                if (averageResult < 0)
                {
                    throw new InvalidPluginExecutionException("Average result cannot be negative.");
                }
                #region Update Parent Employee Performance
                Entity employeePerformanceToUpdate = new Entity(employeePerformanceRef.LogicalName, employeePerformanceRef.Id);
                employeePerformanceToUpdate["agic_averageresult"] = averageResult;
                service.Update(employeePerformanceToUpdate);
                #endregion
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException(ex.Message, ex);
            }
        }
    }
}