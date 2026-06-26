using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using CRF_TRACKER.App_Code;
using CRF_TRACKER.Models;
using Oracle.ManagedDataAccess.Client;

namespace CRF_TRACKER.Controllers
{
    public class ReportsController : Controller
    {
        // Common Date Wise Report Page
        public ActionResult DateWiseReport()
        {
            // Optional: Role check
            if (Session["user_id"] == null)
                return RedirectToAction("Login", "Account");

            return View();
        }

        // AJAX: Get data between dates
        [HttpGet]
        public ActionResult GetDateWiseReport(DateTime fromDate, DateTime toDate)
        {
            List<DevDailyWorkRequest> list = new List<DevDailyWorkRequest>();

            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = @"
                    SELECT d.Daily_Id, d.emp_id, d.dt_of_req, d.reason_for_req, e.emp_name
                    FROM MAAF_INT_CRF_DEVDAILYWORK d
                    JOIN EMPLOYEE_MASTER e ON d.emp_id = e.emp_code
                    WHERE d.dt_of_req BETWEEN :fromDate AND :toDate
                    ORDER BY d.dt_of_req DESC";

                    cmd.Parameters.Add(new OracleParameter("fromDate", fromDate));
                    cmd.Parameters.Add(new OracleParameter("toDate", toDate));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new DevDailyWorkRequest
                            {
                                Daily_Id = reader.GetInt32(0),
                                EmpId = reader.GetInt32(1),
                                DtOfReq = reader.IsDBNull(2) ? (DateTime?)null : reader.GetDateTime(2),
                                ReasonForReq = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                EmpName = reader.IsDBNull(4) ? "" : reader.GetString(4)
                            });
                        }
                    }
                }
            }

            return PartialView("_DateWiseReportTable", list);
        }
    }

}