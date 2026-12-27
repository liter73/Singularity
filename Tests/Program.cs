// Without arguments the rules are checked. Reports print long automatic campaigns for balancing.
switch(args.FirstOrDefault()){
    case null:return CampaignTests.Run()+MatchTests.Run()+NetTests.Run();
    case "--match-rules":return MatchTests.Run();
    case "--net":return NetTests.Run(args.ElementAtOrDefault(1)??"");
    case "--report":CampaignTests.Report();break;
    case "--tactics":CampaignTests.Tactics();break;
    case "--holes":MatchTests.Holes(args);break;
    case "--moves":MatchTests.Moves(args);break;
    case "--matches":MatchTests.Report(args);break;
    default:Console.Error.WriteLine("Unknown report "+args[0]);return 2;
}
return 0;
