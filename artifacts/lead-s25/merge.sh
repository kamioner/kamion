# usage: merge.sh b1 b2 ... ; STATUS.md ours, docs/LICENSES.md union, other conflict -> abort
M=""
for b in "$@"; do
  git merge --no-ff -q -m "merge: $b" $b >/dev/null 2>&1
  if [ -f .git/MERGE_HEAD ]; then
    c=$(git diff --name-only --diff-filter=U); bad=0
    for f in $c; do case $f in STATUS.md) git checkout --ours STATUS.md;; docs/LICENSES.md|research/*README.md|docs/produkty-podlasie-s25.md) git show :1:$f > /tmp/lb 2>/dev/null || : > /tmp/lb; git show :2:$f > /tmp/lo; git show :3:$f > /tmp/lt; git merge-file --union /tmp/lo /tmp/lb /tmp/lt; cp /tmp/lo $f;; *) bad=1;; esac; done
    if [ $bad = 1 ]; then echo "ABORT $b: $(echo $c|tr '\n' ' ')"; git merge --abort || git reset -q --merge; else git add $c; git commit -q --no-edit; fi
  fi
  git merge-base --is-ancestor $b HEAD && M="$M $b"
done
echo "merged:$M"; echo "$M" > /tmp/merged.txt
