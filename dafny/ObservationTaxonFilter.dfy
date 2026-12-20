class {:extern "Bison.Domain.DBObjects.Taxon"} Taxon {
  function {:extern} isSubtaxon(ancestor: Taxon): bool
}

class {:extern "Bison.Domain.DBObjects.Observation"} Observation {
  function {:extern} getTaxon(): Taxon
}

function FilterBy(root: Taxon, obs: seq<Observation>): seq<Observation>
  decreases |obs|
  ensures |FilterBy(root, obs)| <= |obs|
  ensures forall o :: o in FilterBy(root, obs) ==> o in obs && o.getTaxon().isSubtaxon(root)
  ensures forall o :: o in obs && o.getTaxon().isSubtaxon(root) ==> o in FilterBy(root, obs)
{
  if |obs| == 0 then
    []
  else
    var o := obs[0];
    if o.getTaxon().isSubtaxon(root) then
      [o] + FilterBy(root, obs[1..])
    else
      FilterBy(root, obs[1..])
}
