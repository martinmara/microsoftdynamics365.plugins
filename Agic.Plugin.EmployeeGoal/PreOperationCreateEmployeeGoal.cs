using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Agic.Plugin.EmployeeGoal
{
    public class PreOperationCreateEmployeeGoal : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            if (context.Stage != 20 || context.MessageName != "Create" || context.PrimaryEntityName != "agic_employeegoal")
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendFormat("Plug-in non registrato correttamente. Context.Mode: {0}; Context.Stage: {1}; Context.MessageName: {2}; Context.PrimaryEntityName: {3}",
                    context.Mode.ToString(), context.Stage.ToString(), context.MessageName, context.PrimaryEntityName);
                throw new InvalidPluginExecutionException(sb.ToString());
            }

            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);
            Entity targetMessageImage = (Entity)context.InputParameters["Target"];

            try
            {
                decimal weight = targetMessageImage.GetAttributeValue<decimal>("agic_weight");
                
                OptionSetValue result = targetMessageImage.GetAttributeValue<OptionSetValue>("agic_result");
                if (result != null)
                {
                    decimal resultValue = Convert.ToDecimal(result.Value);
                    decimal weightedScore = weight * resultValue;
                    targetMessageImage["agic_weightedscore"] = (decimal)weightedScore;
                }
                else
                {
                    targetMessageImage["agic_weightedscore"] = (decimal)0;
                }
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException("Gabim gjate validimit te money transfer.", ex);
            }
        }
    }
}
