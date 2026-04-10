using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Agic.Plugin.EmployeeGoal
{
    public class PostOperationDeleteEmployeeGoal : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            if (context.Stage != 40 || context.MessageName != "Delete" || context.PrimaryEntityName != "agic_employeegoal")
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendFormat("Plug-in non registrato correttamente. Context.Mode: {0}; Context.Stage: {1}; Context.MessageName: {2}; Context.PrimaryEntityName: {3}",
                    context.Mode.ToString(), context.Stage.ToString(), context.MessageName, context.PrimaryEntityName);
                throw new InvalidPluginExecutionException(sb.ToString());
            }

            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);
            //Entity preImage = context.PreEntityImages["PreImage"];
            try
            {
                Entity preImage = null;

                if (context.PreEntityImages != null && context.PreEntityImages.Contains("PreImage"))
                {
                    preImage = context.PreEntityImages["PreImage"];
                }
                else
                {
                    throw new InvalidPluginExecutionException("PreImage missing for Delete.");
                }
                EntityReference employeePerformanceRef = preImage.GetAttributeValue<EntityReference>("agic_employeeperformanceid");
                EmployeeGoalAverageHelper.RecalculateAverageAndUpdateEmployeePerformance(service, tracingService, employeePerformanceRef);
            }
            catch (Exception ex)
            {
                {
                    throw new InvalidPluginExecutionException(ex.Message, ex);
                }

            }
        }
    }
}
