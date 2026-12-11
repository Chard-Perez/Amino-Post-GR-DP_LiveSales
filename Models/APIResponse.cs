using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace Amino_Post_GR_DP_LiveSales.Models
{
    public class APIResponse
    {
        public class apiResponse
        {
            [JsonProperty("resultcode")]
            public bool ResultCode { get; set; }
            [JsonProperty("resultmessage")]
            public string ResultMessage { get; set; }
            [JsonProperty("goodsreceipts")]
            public List<Result> Results { get; set; }
            [JsonProperty("documents")]
            public List<Result> documents { get; set; }
            [JsonProperty("errors")]
            public List<Error> Errors { get; set; }
            [JsonProperty("results")]
            public List<Result> confirmNo { get; set; }
        }

        public class Result
        {
            [JsonProperty("resultcode")]
            public bool ResultCode { get; set; }
            [JsonProperty("docno")]
            public string docno { get; set; }
            [JsonProperty("originsystem")]
            public string originSystem { get; set; }
            [JsonProperty("systemrefno")]
            public string aminoRefno { get; set; }
            [JsonProperty("resultmessage")]
            public string resultMessage { get; set; }
            [JsonProperty("dpconfirmno")]
            public string dpConfirmDocno { get; set; }
        }

        public class Error
        {
            [JsonProperty("field")]
            public string field { get; set; }
            [JsonProperty("value")]
            public string value { get; set; }
            [JsonProperty("message")]
            public string message { get; set; }
        }
    }
}
