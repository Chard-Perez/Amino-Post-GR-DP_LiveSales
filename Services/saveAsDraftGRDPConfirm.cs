using Amino_Post_GR_DP_LiveSales.Entities;
using Amino_Post_GR_DP_LiveSales.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using Newtonsoft.Json;
using Serilog;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Text;
using static Amino_Post_GR_DP_LiveSales.Models.APIResponse;

namespace Amino_Post_GR_DP_LiveSales.Services
{
    internal class saveAsDraftGRDPConfirm
    {
        private readonly IConfiguration _config;
        private readonly string _dbConnectionString;
        private readonly HttpClient _httpClient;
        private readonly AppDBContext _dbContext;
        private readonly MySqlConnection _bosConnection;
        public saveAsDraftGRDPConfirm(AppDBContext dbContext, IConfiguration config)
        {
            _config = config;
            _dbConnectionString = _config["AppSettings:ConnectionString"];
            _httpClient = new HttpClient();
            _dbContext = dbContext;
            _bosConnection = new MySqlConnection(_config["AppSettings:BOSQAConnectionString"]);

        }

        public async Task<bool> SaveAsDraftGR(string refno)
        {
            try
            {
                bool isValid = true;
                var rows = _dbContext.Set<BOSDP_LiveSales>()
                .Where(p => (!EF.Property<bool>(p, "ISGRCREATED") &&
                    !EF.Property<bool>(p, "ISERROR") &&
                    !EF.Property<bool>(p, "ISCANCELLED") &&
                    string.IsNullOrEmpty(EF.Property<string>(p, "GRDOCNO")) &&
                    EF.Property<string>(p, "WANO") == refno)  || (EF.Property<bool>(p, "ISRERUN") == false && !EF.Property<bool>(p, "ISCANCELLED") && !EF.Property<bool>(p, "ISERROR") && EF.Property<string>(p, "WANO") == refno));

                var results = await _dbContext.Set<BOSDP_LiveSales>()
                    .Where(p =>
                    (!EF.Property<bool>(p, "ISGRCREATED") &&
                    !EF.Property<bool>(p, "ISERROR") &&
                    string.IsNullOrEmpty(EF.Property<string>(p, "GRDOCNO")) &&
                    EF.Property<string>(p, "WANO") == refno) || (EF.Property<bool>(p, "ISRERUN") == false && !EF.Property<bool>(p, "ISCANCELLED") && !EF.Property<bool>(p, "ISERROR") && EF.Property<string>(p, "WANO") == refno))
                    //.GroupBy(p => EF.Property<string>(p, "WANO"))
                    .Select(p => new
                    {
                        WANO = EF.Property<string>(p, "WANO"),
                        docdate = EF.Property<DateTime>(p, "DOCDATE"),
                        systemrefno = EF.Property<string>(p, "WANO"),
                        itemcode = EF.Property<string>(p, "ITEMCODE"),
                        quantity = EF.Property<double>(p, "PLANTKGS"),
                        whscode = EF.Property<string>(p, "TOWHSCODE"),
                        drcode = EF.Property<string>(p, "TOPROFITCENTER"),
                        projcode = EF.Property<string>(p, "IO"),
                        itemcost = EF.Property<double>(p, "ITEMCOST")
                    })
                .ToListAsync();
                // show the results in console, by jsonconverting the results
                Console.WriteLine("Results: " + JsonConvert.SerializeObject(results, Formatting.Indented));

                // aggregate the results by WANO and sum the quantities for each itemcode and return a list
                var processed = results
                .GroupBy(x => new { x.WANO, x.itemcode })
                .Select(g =>
                {
                    var first = g.First();
                    return new
                    {
                        WANO = g.Key.WANO,
                        docdate = first.docdate,
                        systemrefno = first.systemrefno,
                        itemcode = g.Key.itemcode,
                        quantity = g.Sum(x => x.quantity),
                        whscode = first.whscode,
                        drcode = first.drcode,
                        projcode = first.projcode,
                        itemcost = first.itemcost
                    };
                })
                .ToList();
                // show the results in console, by jsonconverting the processed
                Console.WriteLine("Results: " + JsonConvert.SerializeObject(processed, Formatting.Indented));

                string tempDocno = "";
                var groupSaveAsDraft = new Dictionary<string, grHeader>();
                //var groupDPConfirm = new Dictionary<string, DPConfirmDetails>();
                foreach (var item in processed)
                {
                    //if (tempDocno != item.systemrefno)
                    //{
                        tempDocno = item.systemrefno;
                        var grDetails = new grHeader
                        {
                            docdate = DateOnly.FromDateTime(item.docdate),
                            systemrefno = item.systemrefno,
                            movementtype = "423",
                            remarks = "",
                            itemcode = item.itemcode,
                            quantity = (double)item.quantity,
                            whscode = item.whscode,
                            drcode = item.drcode,
                            projcode = item.projcode,
                            itemcost = (double)item.itemcost,
                            sbnids = "",
                            sbncnt = 0,
                            itemremarks = ""
                        };
                    groupSaveAsDraft[item.systemrefno] = grDetails;
                    //}
                }

                foreach (var header in groupSaveAsDraft)
                {
                    var payload = new jsonModel
                    {
                        company = _config["Authorization:Company"],
                        branch = _config["Authorization:Branch"],
                        userid = _config["Authorization:UserId"],
                        jwt = _config["Authorization:JWT"],
                        reftype = "DP",
                        originsystem = "MTECH",
                        goodsreceipts = new List<grHeader> { header.Value }
                    };
                    // check payload
                    Log.Information("Payload: " + JsonConvert.SerializeObject(payload, Formatting.Indented));
                    // check URL
                    Log.Information("URL: " + _config["API:BaseUrlGRQA"]);

                    var response = await _httpClient.PostAsJsonAsync(_config["API:BaseUrlGRQA"], payload);
                    if (response.IsSuccessStatusCode)
                    {
                        var StringContent = await response.Content.ReadAsStringAsync();
                        //Console.WriteLine("Serialized API Response: 1 " + StringContent);
                        apiResponse? result = JsonConvert.DeserializeObject<apiResponse>(StringContent);

                        if (result != null && result.ResultCode)
                        {
                            foreach (var item in result.Results)
                            {
                                var success = _dbContext.BOSDP_LiveSales
                                .Where(x => x.WANO == refno)
                                .ExecuteUpdate(setters => setters
                                    .SetProperty(b => b.ISGRCREATED, true)
                                    .SetProperty(b => b.ISSENT, true)
                                    .SetProperty(b => b.GRDOCNO, item.docno)
                                );
                                isValid = true;

                            }
                            //    isValid = true;
                            //// Update the database to mark the record as sent
                            //var recordsToUpdate = await _dbContext.Set<BOSDP_LiveSales>()
                            //    .Where(p => EF.Property<string>(p, "WANO") == header.Key)
                            //    .ToListAsync();
                            //foreach (var record in recordsToUpdate)
                            //{
                            //    record.ISGRCREATED = true;
                            //    record.GRDOCNO = result.docno; // Assuming the API returns a docno
                            //}
                            //await _dbContext.SaveChangesAsync();
                        }
                        else
                        {
                            Console.WriteLine($"Result Data - WA No.: {refno}, ResultCode: {result.ResultCode}, ResultMessage: {result.ResultMessage}");
                            var success = _dbContext.BOSDP_LiveSales
                                .Where(x => x.WANO == refno)
                                .ExecuteUpdate(setters => setters
                                    .SetProperty(b => b.ISERROR, true)
                                    .SetProperty(b => b.ISSENT, true)
                                    .SetProperty(b => b.ERRORMESSAGE, JsonConvert.SerializeObject(result.Errors))
                                );
                            Console.WriteLine($"Not found {success}");
                            isValid = false;
                        }


                    }
                    else
                    {
                        Log.Error($"Failed to send payload for docno {refno}. Status code: {response.StatusCode}");
                        isValid = false;
                    }


                }
                    
                    //_bosConnection.Open();
                    //_bosConnection.Close();
                    return isValid;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in SaveAsDraftGRDPConfirm: {ex.Message}");
                return false;
            }
        }



    }
}
