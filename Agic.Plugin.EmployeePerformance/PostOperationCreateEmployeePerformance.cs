using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Security.Policy;
using System.Security.Principal;
using System.Text;
using System.Xml.Linq;

namespace Agic.Martin.Plugin.BankAccount
{
    public class PostOperationCreateEmployeePerformance : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            if (context.Stage != 40 || context.MessageName != "Create" || context.PrimaryEntityName != "agic_employeeperformance")
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendFormat("Plug-in non registrato correttamente. Context.Mode: {0}; Context.Stage: {1}; Context.MessageName: {2}; Context.PrimaryEntityName: {3}",
                    context.Mode.ToString(), context.Stage.ToString(), context.MessageName, context.PrimaryEntityName);
                throw new InvalidPluginExecutionException(sb.ToString());
            }

            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(null);

            Entity targetMessageImage = (Entity)context.InputParameters["Target"];

            try
            {
                #region Get EntityReference
                EntityReference employeeRef = targetMessageImage.GetAttributeValue<EntityReference>("agic_agiccontactid");
                if (employeeRef == null)
                {
                    throw new InvalidPluginExecutionException("Employee(agic_contactid) reference is null.");
                }
                Entity employee = service.Retrieve(employeeRef.LogicalName, employeeRef.Id, new ColumnSet("agic_professionid"));
                EntityReference professionRef = employee.GetAttributeValue<EntityReference>("agic_professionid");
                if (professionRef == null)
                {
                    throw new InvalidPluginExecutionException("Profession reference is null for employee.");
                }
                Entity profession = service.Retrieve(professionRef.LogicalName, professionRef.Id, new ColumnSet("agic_name"));
                string professionName = profession.GetAttributeValue<string>("agic_name");
                if (string.IsNullOrEmpty(professionName))
                {
                    throw new InvalidPluginExecutionException("Profession name is null or empty.");
                }
                #endregion
                #region FetchXML
                var fetchXml = $@"<fetch>
                      <entity name=""agic_goalofprofession"">
                        <attribute name=""agic_goalid"" />
                        <attribute name=""agic_weight"" />
                        <filter>
                          <condition attribute=""agic_professionid"" operator=""eq"" value=""{professionRef.Id}"" />
                        </filter>
                        <link-entity name=""agic_goal"" from=""agic_goalid"" to=""agic_goalid"">
                          <filter>
                            <condition attribute=""agic_active"" operator=""eq"" value=""1"" />
                          </filter>
                        </link-entity>
                      </entity>
                    </fetch>";
                EntityCollection goalOfProfessionCollection = service.RetrieveMultiple(new FetchExpression(fetchXml));
                if (goalOfProfessionCollection != null && goalOfProfessionCollection.Entities != null && goalOfProfessionCollection.Entities.Count > 0)
                {
                    foreach (Entity goalOfProfession in goalOfProfessionCollection.Entities)
                    {
                        Entity employeeGoal = new Entity("agic_employeegoal");
                        employeeGoal["agic_name"] = $"Goal_{professionName}";
                        employeeGoal["agic_employeeperformanceid"] = targetMessageImage.ToEntityReference();
                        employeeGoal["agic_goalid"] = goalOfProfession.GetAttributeValue<EntityReference>("agic_goalid");
                        employeeGoal["agic_weight"] = goalOfProfession.GetAttributeValue<decimal>("agic_weight");
                        service.Create(employeeGoal);
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException(ex.Message, ex);
            }
        }
    }
}
