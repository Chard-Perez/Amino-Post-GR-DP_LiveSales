using Amino_Post_GR_DP_LiveSales;
using Amino_Post_GR_DP_LiveSales.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MySqlConnector;
using Newtonsoft.Json;
using Serilog;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using static Amino_Post_GR_DP_LiveSales.Models.APIResponse;

namespace Amino_Post_GR_DP_LiveSales.Services
{
    public class postGRDPConfirm
    {
        private readonly IConfiguration _config;
        private readonly string _dbConnectionString;
        private readonly HttpClient _httpClient;
        private readonly AppDBContext _dbContext;
        private readonly MySqlConnection _bosConnection;
        public postGRDPConfirm(IConfiguration config, AppDBContext dbContext)
        {
            _config = config;
            _dbConnectionString = _config["AppSettings:ConnectionString"]
               ?? throw new InvalidOperationException("DefaultConnection string is missing.");
            _httpClient = new HttpClient();
            _dbContext = dbContext;
            _bosConnection = new MySqlConnection(_config["AppSettings:BOSQAConnectionString"]);
        }

        public async Task<bool> postGRAPI<TEntity>(string refno) where TEntity : class
        {
            try
            {
                var isValid = true;
                var results = await _dbContext.Set<TEntity>()
                .Where(p =>
                    EF.Property<string>(p, "WANO") == refno &&
                    EF.Property<bool>(p, "ISGRCREATED") &&
                    !string.IsNullOrEmpty(EF.Property<string>(p, "GRDOCNO")) &&
                    !EF.Property<bool>(p, "ISGRPOSTED") &&
                    !EF.Property<bool>(p, "ISERROR") &&
                    !EF.Property<bool>(p, "ISCANCELLED"))
                .GroupBy(p => EF.Property<string>(p, "WANO"))
                .Select(g => new
                {
                    refno = g.Key,
                    itemCount = g.Count(),
                    grdocno = EF.Property<string>(g.First(), "GRDOCNO")
                })
                .ToListAsync();
                foreach (var item in results)
                {
                      isValid = await CreateSendPayload<TEntity>(item.refno, item.grdocno);
                }

                return isValid;
            }
            catch (Exception ex)
            {
                Log.Error($"Error in postGRAPI: {ex.Message}");
                return false;
            }
            
        }

        public async Task<bool> CreateSendPayload<TEntity>(string docno, string grdocno) where TEntity : class
        {
            try
            {
                var isValid = true;
                var jsonString = new jsonModel
                {
                    company = _config["Authorization:Company"],
                    branch = _config["Authorization:Branch"],
                    userid = _config["Authorization:UserId"],
                    jwt = _config["Authorization:JWT"],
                    originsystem = "MTECH",
                    grdocno = new List<string> { grdocno }
                };
                // check payload
                Console.WriteLine("Payload: " + JsonConvert.SerializeObject(jsonString, Formatting.Indented));
                //check URL
                Console.WriteLine("URL: " + _config["API:BaseUrlGRPostQA"]);


                var response = await _httpClient.PostAsJsonAsync(_config["API:BaseUrlGRPostQA"], jsonString);
                if (response.IsSuccessStatusCode)
                {
                    var StringContent = await response.Content.ReadAsStringAsync();
                    apiResponse? result = JsonConvert.DeserializeObject<apiResponse>(StringContent);
                    if (result.ResultCode)
                    {

                        foreach (var item in result.documents)
                        {
                            var success = _dbContext.Set<TEntity>()
                                .Where(x => EF.Property<string>(x, "WANO") == docno)
                                .ExecuteUpdate(setters => setters
                                    .SetProperty(b => EF.Property<bool>(b, "ISGRPOSTED"), true)
                                    .SetProperty(b => EF.Property<bool>(b, "ISPOSTEDCSV"), true)
                                );
                            if (success > 0)
                            {
                                Log.Information($"Successfully updated ISGRPOSTED and ISPOSTEDCSV for docno {docno}");
                                isValid = true;
                            }
                            else
                            {
                                Log.Warning($"No records updated for docno {docno}. Check if the record exists and meets the criteria.");
                                isValid = false;

                            }
                        }
                    }
                    else
                    {
                        Log.Error($"Result Data - DocNo: {docno}, ResultCode: {result.ResultCode}, ResultMessage: {result.ResultMessage}");
                        var success = _dbContext.Set<TEntity>()
                            .Where(x => EF.Property<string>(x, "WANO") == docno)
                            .ExecuteUpdate(setters => setters
                                .SetProperty(b => EF.Property<bool>(b, "ISERROR"), true)
                                .SetProperty(b => EF.Property<bool>(b, "ISSENT"), true)
                                .SetProperty(b => EF.Property<string>(b, "ERRORMESSAGE"), JsonConvert.SerializeObject(result.Errors))
                            );
                        Log.Error($"Error updating record for docno {docno}. Check the database for details.");
                        isValid = false;
                    }

                }
                else
                {
                    Log.Error($"Failed to send payload for docno {docno}. Status code: {response.StatusCode}");
                    isValid = false;
                }

                return isValid;

            }
            catch (Exception ex)
            {
                Log.Error($"Error in CreateSendPayload: {ex.Message}");
                return false;
            }
        }
    }
}
