using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Agic.Plugin.EmployeeGoal
{
    public class PreOperationUpdateEmployeeGoal : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            if (context.Stage != 20 || context.MessageName != "Update" || context.PrimaryEntityName != "agic_employeegoal")
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendFormat("Plug-in non registrato correttamente. Context.Mode: {0}; Context.Stage: {1}; Context.MessageName: {2}; Context.PrimaryEntityName: {3}",
                    context.Mode.ToString(), context.Stage.ToString(), context.MessageName, context.PrimaryEntityName);
                throw new InvalidPluginExecutionException(sb.ToString());
            }

            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);
            Entity targetMessageImage = (Entity)context.InputParameters["Target"];
            Entity preMessageImage = context.PreEntityImages["PreImage"];

            try
            {
                if (!targetMessageImage.Contains("agic_result") && !preMessageImage.Contains("agic_result"))
                {
                    throw new InvalidPluginExecutionException("agic_result attribute is missing.");
                }
                if (!targetMessageImage.Contains("agic_weight") && !preMessageImage.Contains("agic_weight"))
                {
                    throw new InvalidPluginExecutionException("agic_weight attribute is missing.");

                }
                decimal result = targetMessageImage.Contains("agic_result") ? targetMessageImage.GetAttributeValue<OptionSetValue>("agic_result").Value : preMessageImage.GetAttributeValue<OptionSetValue>("agic_result").Value;
                if (result < 0)
                {
                    throw new InvalidPluginExecutionException("agic_result value is invalid.");
                }
                decimal weight = targetMessageImage.Contains("agic_weight") ? targetMessageImage.GetAttributeValue<decimal>("agic_weight") : preMessageImage.GetAttributeValue<decimal>("agic_weight");
                if (weight < 0)
                {
                    throw new InvalidPluginExecutionException("agic_weight value is invalid.");
                }
                decimal weightedScore = weight * result;
                targetMessageImage["agic_weightedscore"] = weightedScore;
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException("Gabim gjate update te employee goal", ex);
            }
        }

    }
}
